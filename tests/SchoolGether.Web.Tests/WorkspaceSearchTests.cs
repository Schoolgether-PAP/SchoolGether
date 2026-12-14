using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolGether.Web.Layout;
using Microsoft.JSInterop;
using System.Reflection;

#pragma warning disable BL0006
namespace SchoolGether.Web.Tests;

public sealed class WorkspaceSearchTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Optional_keyboard_module_failure_does_not_break_search(bool throws)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new SearchRenderer(services);
        var requests = new List<string>();
        var component = new WorkspaceSearch();
        typeof(WorkspaceSearch).GetProperty("JavaScript", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(component, new UnavailableModule(throws));
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(component, new()
            {
                [nameof(WorkspaceSearch.SearchRequested)] = EventCallback.Factory.Create<string>(new object(), requests.Add)
            });
            await renderer.Input("biologia");
        });
        Assert.Equal(new[] { "biologia" }, requests);
    }

    private sealed class UnavailableModule(bool throws) : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, default, args);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            throws ? ValueTask.FromException<TValue>(new JSException("Module unavailable")) : ValueTask.FromResult(default(TValue)!);
    }

    [Fact]
    public async Task Rapid_input_only_requests_latest_value_and_dispose_cancels_pending_search()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new SearchRenderer(services);
        var requests = new List<string>();
        var values = new List<string>();
        var component = new WorkspaceSearch();
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(component, new()
        {
            [nameof(WorkspaceSearch.ValueChanged)] = EventCallback.Factory.Create<string>(new object(), values.Add),
            [nameof(WorkspaceSearch.SearchRequested)] = EventCallback.Factory.Create<string>(new object(), requests.Add)
        }));
        var first = renderer.Dispatcher.InvokeAsync(() => renderer.Input("bio"));
        var second = renderer.Dispatcher.InvokeAsync(() => renderer.Input("biologia"));
        await Task.WhenAll(first, second);
        Assert.Equal(new[] { "bio", "biologia" }, values);
        Assert.Equal(new[] { "biologia" }, requests);
        var last = renderer.Dispatcher.InvokeAsync(() => renderer.Input("cancelada"));
        await renderer.Dispatcher.InvokeAsync(component.Dispose);
        await last;
        Assert.Single(requests);
    }

    [Fact]
    public async Task Arrow_keys_select_suggestions_enter_selects_and_escape_closes()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new SearchRenderer(services);
        var selected = new List<WorkspaceSearchSuggestion>();
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(new WorkspaceSearch(), new()
            {
                [nameof(WorkspaceSearch.Value)] = "bio",
                [nameof(WorkspaceSearch.Suggestions)] = new[] { new WorkspaceSearchSuggestion("1", "Biologia"), new WorkspaceSearchSuggestion("2", "Biologia 10") },
                [nameof(WorkspaceSearch.SuggestionSelected)] = EventCallback.Factory.Create<WorkspaceSearchSuggestion>(new object(), selected.Add)
            });
            await renderer.Key("ArrowDown");
            Assert.EndsWith("-option-0", renderer.Attribute("aria-activedescendant"));
            await renderer.Key("ArrowDown");
            await renderer.Key("Enter");
            Assert.Equal("2", Assert.Single(selected).Key);
            await renderer.Key("ArrowDown");
            await renderer.Key("Escape");
            Assert.Equal("false", renderer.Attribute("aria-expanded"));
            await renderer.Key("Enter");
            Assert.Single(selected);
        });
    }

    [Fact]
    public async Task Highlight_escapes_external_text_and_marks_every_literal_match()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<SearchHighlight>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(SearchHighlight.Text)] = "<img src=x onerror=alert(1)> BIO biologia",
                [nameof(SearchHighlight.Query)] = "bio"
            }));
            return result.ToHtmlString();
        });
        Assert.DoesNotContain("<img", html);
        Assert.Contains("&lt;img", html);
        Assert.Equal(2, html.Split("<mark").Length - 1);
    }

    [Fact]
    public async Task Parameter_echo_preserves_debounce_but_external_reset_invalidates_pending_request()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new SearchRenderer(services);
        var requests = new List<string>();
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(new WorkspaceSearch(), new()
        {
            [nameof(WorkspaceSearch.SearchRequested)] = EventCallback.Factory.Create<string>(new object(), requests.Add)
        }));
        var pending = renderer.Dispatcher.InvokeAsync(() => renderer.Input("bio"));
        await renderer.Dispatcher.InvokeAsync(() => renderer.Update(new() { [nameof(WorkspaceSearch.Value)] = "bio" }));
        await pending;
        Assert.Equal(new[] { "bio" }, requests);
        var stale = renderer.Dispatcher.InvokeAsync(() => renderer.Input("antiga"));
        await renderer.Dispatcher.InvokeAsync(() => renderer.Update(new() { [nameof(WorkspaceSearch.Value)] = "nova" }));
        await stale;
        Assert.Single(requests);
        Assert.Equal("nova", renderer.Attribute("value"));
    }

    [Fact]
    public async Task Clear_cancels_pending_search_and_keeps_filter_chips_and_disposed_handlers_are_inert()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new SearchRenderer(services);
        var requests = new List<string>();
        var clearSearch = 0;
        var clearFilters = 0;
        var component = new WorkspaceSearch();
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(component, new()
        {
            [nameof(WorkspaceSearch.Chips)] = new[] { new WorkspaceSearchChip("year", "2026/2027") },
            [nameof(WorkspaceSearch.SearchRequested)] = EventCallback.Factory.Create<string>(new object(), requests.Add),
            [nameof(WorkspaceSearch.ClearSearch)] = EventCallback.Factory.Create(new object(), () => clearSearch++),
            [nameof(WorkspaceSearch.ClearFilters)] = EventCallback.Factory.Create(new object(), () => clearFilters++)
        }));
        var pending = renderer.Dispatcher.InvokeAsync(() => renderer.Input("bio"));
        await renderer.Dispatcher.InvokeAsync(() => renderer.Click(0));
        await pending;
        Assert.Equal(new[] { "" }, requests);
        Assert.Equal(1, clearSearch);
        Assert.Equal(0, clearFilters);
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            component.Dispose();
            await renderer.Key("Enter");
            await renderer.Input("ignorada");
        });
        Assert.Single(requests);
    }

    [Fact]
    public async Task Empty_state_only_offers_authorized_actions_and_encodes_query()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<WorkspaceSearchEmpty>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(WorkspaceSearchEmpty.Query)] = "<script>alert(1)</script>"
            }));
            return result.ToHtmlString();
        });
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<button", html);
    }

    [Fact]
    public async Task Filter_selection_notifies_once_and_disabled_filter_does_not_change()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new SearchRenderer(services);
        var values = new List<string>();
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(new WorkspaceFilter(), new()
            {
                [nameof(WorkspaceFilter.Options)] = new[] { new WorkspaceFilterOption("all", "Todos"), new WorkspaceFilterOption("active", "Ativos") },
                [nameof(WorkspaceFilter.ValueChanged)] = EventCallback.Factory.Create<string>(new object(), values.Add)
            });
            await renderer.Change(1);
            Assert.Equal(new[] { "active" }, values);
            await renderer.Update(new() { [nameof(WorkspaceFilter.Disabled)] = true });
            await renderer.Click(0);
            Assert.Equal("true", renderer.Attribute("aria-disabled"));
            Assert.Single(values);
        });
    }

    private sealed class SearchRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        private int root;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component, Dictionary<string, object?> parameters) => RenderRootComponentAsync(root = AssignRootComponentId(component), ParameterView.FromDictionary(parameters));
        public Task Update(Dictionary<string, object?> parameters) => RenderRootComponentAsync(root, ParameterView.FromDictionary(parameters));
        public Task Input(string value) => DispatchEventAsync(Event("oninput"), null, new ChangeEventArgs { Value = value });
        public Task Click(int index) => DispatchEventAsync(Event("onclick", index), null, EventArgs.Empty);
        public Task Change(int index) => DispatchEventAsync(Event("onchange", index), null, new ChangeEventArgs());
        public Task Key(string key) => DispatchEventAsync(Event("onkeydown"), null, new KeyboardEventArgs { Key = key });
        public string? Attribute(string name) => Frames().FirstOrDefault(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == name).AttributeValue?.ToString();
        private RenderTreeFrame[] Frames() { var frames = GetCurrentRenderTreeFrames(root); return frames.Array.Take(frames.Count).ToArray(); }
        private ulong Event(string name, int index = 0) => Frames().Where(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == name).ElementAt(index).AttributeEventHandlerId;
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
}
