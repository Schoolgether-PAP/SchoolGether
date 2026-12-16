using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using SchoolGether.Web.Layout;

namespace SchoolGether.Web.Tests;

#pragma warning disable BL0006
public sealed class WorkspaceFilterTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Closing_filter_returns_focus_to_its_summary(bool escape)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new FilterRenderer(services);
        var filter = new WorkspaceFilter();
        var js = new FocusJs();
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(filter);
            await renderer.Event("onclick", EventArgs.Empty);
            var reference = typeof(WorkspaceFilter).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .SingleOrDefault(field => field.FieldType == typeof(ElementReference));
            reference?.SetValue(filter, new ElementReference("filter-summary", new WebElementReferenceContext(js)));
            await renderer.Event(escape ? "onkeydown" : "onchange", escape ? new KeyboardEventArgs { Key = "Escape" } : new ChangeEventArgs());
        });
        Assert.Equal("Blazor._internal.domWrapper.focus", js.LastCall);
    }

    sealed class FocusJs : IJSRuntime
    {
        public string? LastCall;
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) { LastCall = identifier; return ValueTask.FromResult(default(T)!); }
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) => InvokeAsync<T>(identifier,args);
    }
    sealed class FilterRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        int root; public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component) => RenderRootComponentAsync(root = AssignRootComponentId(component), ParameterView.FromDictionary(new Dictionary<string, object?> { ["Options"] = new[] { new WorkspaceFilterOption("all", "Todos") } }));
        public Task Event(string name, EventArgs args)
        {
            var frames = GetCurrentRenderTreeFrames(root);
            var frame = frames.Array.Take(frames.Count).Single(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == name);
            return DispatchEventAsync(frame.AttributeEventHandlerId, null, args);
        }
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
}
