using Hrot.Training.Contracts;
using Microsoft.AspNetCore.Components;

namespace Hrot.Training.Web.Shared;

/// <summary>The base of every signed-in page: the session guard, the clock, and one way to turn a <c>Result</c> into a value or a message (a refusal is a value, A-1).</summary>
public abstract class InstructorPage : ComponentBase
{
    [Inject] protected IInstructorService Service { get; set; } = default!;
    [Inject] protected InstructorState State { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;
    [Inject] protected TimeProvider Clock { get; set; } = default!;

    protected string? Error { get; set; }
    protected DateTime Now => Clock.GetUtcNow().UtcDateTime;

    /// <summary>The session, or null after sending the browser to /login.</summary>
    protected InstructorSession? Session
    {
        get
        {
            if (State.Session is { } s) return s;
            Nav.NavigateTo("/login");
            return null;
        }
    }

    /// <summary>The value of a successful call; a refusal sets <see cref="Error"/> (a dead session signs out and goes to /login).</summary>
    protected T? Take<T>(Result<T> r) where T : class
    {
        if (r.Ok) { Error = null; return r.Value; }
        Refused(r.Refusal!);
        return null;
    }

    /// <summary>A call that answers yes/no: true when it succeeded and said yes; a refusal sets <see cref="Error"/>.</summary>
    protected bool Done(Result<bool> r)
    {
        if (r.Ok) { Error = null; return r.Value; }
        Refused(r.Refusal!);
        return false;
    }

    protected void Refused(Refusal f)
    {
        Error = f.Message;
        if (f.Code == RefusalCode.SessionExpired) { State.SignOut(); Nav.NavigateTo("/login"); }
    }
}
