using System.Diagnostics;
using TheSingularityWorkshop.FSM_API;

namespace TheSingularityWorkshop.FSM_REST;

/// <summary>
/// Executes one REST request while recording its lifecycle in an FSM_API state machine.
/// </summary>
/// <remarks>
/// The FSM represents transport execution lifecycle, not HTTP business meaning: a received
/// 404 is a completed transport operation whose response reports a non-success status.
/// Each invocation owns its context and handle; the registered definition is shared.
/// </remarks>
public static class RestFsmExecutor
{
    private const string DefinitionName = "TheSingularityWorkshop.FSM_REST.Execution";
    private const string ProcessingGroup = "FSM_REST";
    private const string LifecycleRecordingExceptionKey = "FSM_REST.LifecycleRecordingException";
    private const string CleanupExceptionKey = "FSM_REST.CleanupException";

    static RestFsmExecutor()
    {
        TheSingularityWorkshop.FSM_API.FsmApi.Create.CreateProcessingGroup(ProcessingGroup);
        TheSingularityWorkshop.FSM_API.FsmApi.Create.CreateFiniteStateMachine(DefinitionName, 0, ProcessingGroup)
            .State("Ready", context => LogStateEntry(context, "Ready"), null, null)
            .State("Sending", context => LogStateEntry(context, "Sending"), null, null)
            .State("Completed", context => LogStateEntry(context, "Completed"), null, null)
            .State("Failed", context => LogStateEntry(context, "Failed"), null, null)
            .State("Cancelled", context => LogStateEntry(context, "Cancelled"), null, null)
            .Transition("Ready", "Sending", context => ((ExecutionContext)context).TargetState == "Sending")
            .Transition("Sending", "Completed", context => ((ExecutionContext)context).TargetState == "Completed")
            .Transition("Sending", "Failed", context => ((ExecutionContext)context).TargetState == "Failed")
            .Transition("Sending", "Cancelled", context => ((ExecutionContext)context).TargetState == "Cancelled")
            .BuildDefinition();
    }

    /// <summary>Sends a request and records Ready → Sending → Completed/Failed/Cancelled using FSM_API.</summary>
    public static async Task<RestResponse> SendAsync(
        RestRequest request,
        IRestTransport transport,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(transport);

        var context = new ExecutionContext();
        var handle = TheSingularityWorkshop.FSM_API.FsmApi.Create.CreateInstance(DefinitionName, context, ProcessingGroup);
        Exception? operationException = null;
        try
        {
            try
            {
                AdvanceToState(handle, context, "Sending");

                RestResponse response;
                try
                {
                    response = await transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
                {
                    TryRecordTerminalState(handle, context, "Cancelled", exception);
                    throw;
                }
                catch (Exception exception)
                {
                    TryRecordTerminalState(handle, context, "Failed", exception);
                    throw;
                }

                AdvanceToState(handle, context, "Completed");
                return response;
            }
            catch (Exception exception)
            {
                operationException = exception;
                throw;
            }
        }
        finally
        {
            try
            {
                TheSingularityWorkshop.FSM_API.FsmApi.Interaction.DestroyInstance(handle);
            }
            catch (Exception cleanupException)
            {
                if (operationException is null)
                    throw;
                TryAttachSecondaryException(operationException, cleanupException, CleanupExceptionKey);
            }
        }
    }

    private static void AdvanceToState(
        FSMHandle handle,
        ExecutionContext context,
        string targetState)
    {
        context.TargetState = targetState;

        // FSM_API invokes OnEnter on the step after a transition commits. Step twice:
        // once to enter the prior state/commit the transition, then to enter the target.
        handle.Update(ProcessingGroup);
        if (handle.CurrentState != targetState)
            throw new InvalidOperationException(
                $"REST execution FSM did not transition to '{targetState}'; state is '{handle.CurrentState}'.");

        handle.Update(ProcessingGroup);
        if (!handle.HasEnteredCurrentState || handle.CurrentState != targetState)
            throw new InvalidOperationException(
                $"REST execution FSM did not enter '{targetState}'; state is '{handle.CurrentState}'.");
    }

    private static void TryRecordTerminalState(
        FSMHandle handle,
        ExecutionContext context,
        string targetState,
        Exception originalException)
    {
        try
        {
            AdvanceToState(handle, context, targetState);
        }
        catch (Exception lifecycleException)
        {
            // Recording failure is secondary: never replace the exception from the transport.
            TryAttachSecondaryException(originalException, lifecycleException, LifecycleRecordingExceptionKey);
        }
    }

    private static void LogStateEntry(IStateContext stateContext, string state)
    {
        try
        {
            var context = (ExecutionContext)stateContext;
            Trace.TraceInformation(
                "FSM_REST lifecycle entry: invocation={0}; state={1}; context={2}",
                context.InvocationId,
                state,
                context.Name);
        }
        catch
        {
            // Diagnostics are best-effort and must never alter FSM or transport behavior.
        }
    }

    private static void TryAttachSecondaryException(
        Exception originalException,
        Exception secondaryException,
        string dataKey)
    {
        try
        {
            originalException.Data[dataKey] = secondaryException;
        }
        catch
        {
            // Preserve the original exception even if its Data dictionary cannot be updated.
        }
    }

    private sealed class ExecutionContext : IStateContext
    {
        public Guid InvocationId { get; } = Guid.NewGuid();
        public string Name { get; set; } = "FSM_REST request execution";
        public bool IsValid { get; set; } = true;
        public string TargetState { get; set; } = "Ready";
    }
}
