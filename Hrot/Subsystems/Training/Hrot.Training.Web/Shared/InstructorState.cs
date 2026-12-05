using Hrot.Training.Contracts;

namespace Hrot.Training.Web.Shared;

/// <summary>The signed-in instructor — in memory only (a reload signs in again; no token is kept in browser storage).</summary>
public sealed class InstructorState
{
    public InstructorSession? Session { get; private set; }
    public event Action? Changed;

    public void SignIn(InstructorSession s) { Session = s; Changed?.Invoke(); }
    public void SignOut() { Session = null; Changed?.Invoke(); }
}
