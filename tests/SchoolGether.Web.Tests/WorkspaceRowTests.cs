using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolGether.Web.Layout;

#pragma warning disable BL0006 // Exercise the native button callbacks without a new test dependency.

namespace SchoolGether.Web.Tests;

public sealed class WorkspaceRowTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Secondary_action_does_not_open_row_and_disabled_row_cannot_activate(bool disabled)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new RowRenderer(services);
        var opens = 0;
        var edits = 0;
        var row = new WorkspaceRow();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(WorkspaceRow.Disabled)] = disabled,
            [nameof(WorkspaceRow.OnOpen)] = EventCallback.Factory.Create(new object(), () => opens++),
            [nameof(WorkspaceRow.ChildContent)] = (RenderFragment)(builder => builder.AddContent(0, "Trabalho de grupo")),
            [nameof(WorkspaceRow.Actions)] = (RenderFragment)(builder =>
            {
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "type", "button");
                builder.AddAttribute(2, "onclick", EventCallback.Factory.Create(new object(), () => edits++));
                builder.AddContent(3, "Editar");
                builder.CloseElement();
            })
        });
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(row, parameters);
            await renderer.Click(1);
            Assert.Equal(0, opens);
            Assert.Equal(1, edits);
            await renderer.Click(0);
        });
        Assert.Equal(disabled ? 0 : 1, opens);
        Assert.Equal(1, edits);
    }

    private sealed class RowRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        private int root;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component, ParameterView parameters) => RenderRootComponentAsync(root = AssignRootComponentId(component), parameters);
        public Task Click(int index)
        {
            var frames = GetCurrentRenderTreeFrames(root);
            var handlers = frames.Array.Take(frames.Count).Where(frame => frame.FrameType == RenderTreeFrameType.Attribute && frame.AttributeName == "onclick").ToArray();
            return DispatchEventAsync(handlers[index].AttributeEventHandlerId, null, EventArgs.Empty);
        }
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
}
