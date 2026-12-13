using Bunit;
using Hrot.Training.Contracts;
using Hrot.Training.Testing;
using Hrot.Training.Web.Shared;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Hrot.Training.Web.Tests;

/// <summary>A fixed "now" for the pages (their "2 d" / "today" cells).</summary>
public sealed class FixedTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Every page rail renders against <see cref="DemoInstructorService"/> (the mockup's figures), signed in as Sgt. Petr Novák.</summary>
public abstract class PageRailBase : TestContext
{
    protected readonly FixedTime Time = new();
    protected readonly DemoInstructorService Demo;
    protected readonly InstructorState State = new();

    protected PageRailBase(bool signedIn = true)
    {
        Demo = new DemoInstructorService(() => Time.Now.UtcDateTime);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<IInstructorService>(Demo);
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddSingleton(State);
        if (signedIn) State.SignIn(Demo.LogInInstructorAsync("novak", "dev").Result.Value!);
    }

    /// <summary>The dialog provider of the last <see cref="Page{TComponent}"/> — a dialog's markup lives here, not in the page.</summary>
    protected IRenderedComponent<MudDialogProvider> DialogHost { get; private set; } = default!;

    /// <summary>Signs in as Maj. Jana Horáková, the Admin (the only role that edits plans, PE-8).</summary>
    protected void SignInAdmin() => State.SignIn(Demo.LogInInstructorAsync("horakova", "dev").Result.Value!);

    /// <summary>The providers a MudBlazor page needs (popovers, dialogs), rendered once.</summary>
    protected IRenderedComponent<TComponent> Page<TComponent>(Action<Bunit.ComponentParameterCollectionBuilder<TComponent>>? parameters = null) where TComponent : Microsoft.AspNetCore.Components.IComponent
    {
        RenderComponent<MudPopoverProvider>();
        DialogHost = RenderComponent<MudDialogProvider>();
        return parameters is null ? RenderComponent<TComponent>() : RenderComponent<TComponent>(parameters);
    }
}
