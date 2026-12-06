using Microsoft.JSInterop;

namespace SchoolGether.Web.Tests;

internal sealed class TestJsRuntime : IJSRuntime
{
    public bool Confirm { get; set; } = true;
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => new((TValue)(object)Confirm);
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
}
