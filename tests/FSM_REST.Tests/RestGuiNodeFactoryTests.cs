using TheSingularityWorkshop.FSM_REST;
using TheSingularityWorkshop.FSM_REST.GUI;
using Xunit;

namespace FSM_REST.Tests;

public sealed class RestGuiNodeFactoryTests
{
    [Fact]
    public void Create_MapsInputsAndStableCommandIntoGuiTree()
    {
        var operation = new RestOperationDescriptor(
            "GET", "/people/{id}", "getPerson", "Get person", null,
            new[]
            {
                new RestParameterDescriptor("id", "path", true, "string", null, "Person identifier")
            },
            null);
        var mapping = new RestGuiMapping(
            operation,
            "Load person",
            "form",
            new[] { new RestGuiInputMapping("id", "Person ID", "text", "selection.personId", true) },
            "views.person");

        var tree = RestGuiNodeFactory.Create(mapping, "person-form");

        Assert.Equal("getPerson", tree.Properties["restOperationId"]);
        Assert.Equal("form", tree.Properties["presentation"]);
        var input = tree.Find("person-form-input-id");
        Assert.Equal("id", input.Properties["parameterName"]);
        Assert.Equal("true", input.Properties["required"]);
        Assert.Equal("selection.personId", input.Properties["sourcePath"]);
        Assert.Equal("fsm-rest:getPerson", tree.Find("person-form-execute").Properties["onClickCommand"]);
        Assert.Equal("views.person", tree.Find("person-form-result").Properties["resultTarget"]);
    }

    [Fact]
    public void Create_EmitsRequestBodyInputNode()
    {
        var operation = new RestOperationDescriptor(
            "POST", "/people", "createPerson", "Create person", null, [],
            new RestRequestBodyDescriptor(true, ["application/json"], "object", null));
        var mapping = RestGuiOperationMappingFactory.Create(operation);

        var tree = RestGuiNodeFactory.Create(mapping, "create-person");
        var body = tree.Find("create-person-body");

        Assert.Equal("$body", body.Properties["inputName"]);
        Assert.Equal("true", body.Properties["required"]);
        Assert.Equal("json", body.Properties["valueType"]);
        Assert.Equal("application/json", body.Properties["contentType"]);
    }

    [Fact]
    public void GetCommandId_RejectsBlankOperation()
    {
        Assert.Throws<ArgumentException>(() => RestGuiNodeFactory.GetCommandId(" "));
    }
}
