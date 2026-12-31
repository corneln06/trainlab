using Microsoft.AspNetCore.DataProtection;

using Shouldly;

using TrainLab.Modules.Strava.Connections;

namespace TrainLab.UnitTests.Strava;

public class OAuthStateTests
{
    private readonly OAuthState _state = new(new EphemeralDataProtectionProvider(), TimeProvider.System);

    [Fact]
    public void A_state_with_its_cookie_identifies_the_user()
    {
        var userId = Guid.NewGuid();
        var (state, nonce) = _state.Create(userId);

        _state.Validate(state, nonce).ShouldBe(userId);
    }

    [Fact]
    public void A_state_from_another_browser_is_rejected()
    {
        var (state, _) = _state.Create(Guid.NewGuid());
        var (_, otherNonce) = _state.Create(Guid.NewGuid());

        _state.Validate(state, otherNonce).ShouldBeNull();
        _state.Validate(state, null).ShouldBeNull();
    }

    [Fact]
    public void A_forged_state_is_rejected() =>
        _state.Validate("not-a-real-state", "abc").ShouldBeNull();
}
