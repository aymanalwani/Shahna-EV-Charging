namespace ChargingStation.Models;

// Fields shared by all account types, so sign-in, lockout and password logic lives in one place.
// Kept in a separate partial file so re-scaffolding doesn't overwrite it.
public interface ILoginAccount
{
    string Password { get; set; }
    bool MustChangePassword { get; set; }
    int FailedLoginCount { get; set; }
    DateTime? LockoutEnd { get; set; }
    DateTime? LastFailedLogin { get; set; }
    int PasswordVersion { get; set; }
}

public partial class Owner : ILoginAccount { }
public partial class StationAdmin : ILoginAccount { }
public partial class Staff : ILoginAccount { }
public partial class Customer : ILoginAccount { }
