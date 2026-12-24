using FluentAssertions;
using Garden.Share;
using Moq;
using Orchid.Mobile.Service;
using Xunit;

namespace Orchid.UnitTests.Mobile;

/// <summary>
/// 로그인으로 보관한 토큰이 릴레이 연결에 공급되는지 검증합니다.
/// </summary>
public sealed class MobileRelayTokenTest
{
    [Fact]
    public async Task RelayTokenWhenLoggedInShouldReturnStoredAccessToken()
    {
        // Given
        Mock<IResourceOwnerAuth> auth = new();
        auth.Setup(x => x.IsLoggedInAsync()).ReturnsAsync(true);
        Mock<ITokenStore> store = new();
        store.Setup(x => x.GetAccessTokenAsync()).ReturnsAsync("stored-token");
        await using ServiceProvider services = CreateServices(auth, store);

        // When
        string? token = await RelayTokenProvider.GetAsync(services);

        // Then
        token.Should().Be("stored-token");
    }

    [Fact]
    public async Task RelayTokenWhenRefreshedShouldReturnRenewedAccessToken()
    {
        // Given
        string stored = "expired-token";
        Mock<IResourceOwnerAuth> auth = new();
        auth.Setup(x => x.IsLoggedInAsync()).Callback(() => stored = "renewed-token").ReturnsAsync(true);
        Mock<ITokenStore> store = new();
        store.Setup(x => x.GetAccessTokenAsync()).ReturnsAsync(() => stored);
        await using ServiceProvider services = CreateServices(auth, store);

        // When
        string? token = await RelayTokenProvider.GetAsync(services);

        // Then
        token.Should().Be("renewed-token");
    }

    [Fact]
    public async Task RelayTokenWhenNotLoggedInShouldReturnNull()
    {
        // Given
        Mock<IResourceOwnerAuth> auth = new();
        auth.Setup(x => x.IsLoggedInAsync()).ReturnsAsync(false);
        Mock<ITokenStore> store = new();
        store.Setup(x => x.GetAccessTokenAsync()).ReturnsAsync("stale-token");
        await using ServiceProvider services = CreateServices(auth, store);

        // When
        string? token = await RelayTokenProvider.GetAsync(services);

        // Then
        token.Should().BeNull();
    }

    [Fact]
    public void MauiProgramShouldSupplyRelayTokenProvider()
    {
        // Given
        string program = ReadSource("src/Maui/MauiProgram.cs");

        // When & Then
        program.Should().Contain("new RelayOptions(hubUri, () => RelayTokenProvider.GetAsync(sp))");
    }

    [Fact]
    public void RelayStartShouldBeReachableOnlyAfterLogin()
    {
        // Given
        string mobileApp = ReadSource("src/Maui/Component/MobileApp/MobileApp.razor");

        // When
        int anonymousBranch = mobileApp.IndexOf("@if (!AuthService.IsAuthenticated)", StringComparison.Ordinal);
        int authenticatedBranch = mobileApp.IndexOf("            else\n", anonymousBranch, StringComparison.Ordinal);
        int relayStart = mobileApp.IndexOf("=\"StartRelayAsync\"", StringComparison.Ordinal);

        // Then
        anonymousBranch.Should().BePositive();
        authenticatedBranch.Should().BeGreaterThan(anonymousBranch);
        relayStart.Should().BeGreaterThan(authenticatedBranch);
        mobileApp.LastIndexOf("=\"StartRelayAsync\"", StringComparison.Ordinal).Should().Be(relayStart);
    }

    // 실제 앱처럼 스코프 수명으로 등록하고, 루트에서 직접 해석하면 실패하게 한다.
    private static ServiceProvider CreateServices(Mock<IResourceOwnerAuth> auth, Mock<ITokenStore> store)
    {
        return new ServiceCollection()
            .AddScoped(_ => auth.Object)
            .AddScoped(_ => store.Object)
            .BuildServiceProvider(validateScopes: true);
    }

    private static string ReadSource(string relativePath)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Orchid.Mobile.slnx")))
        {
            directory = directory.Parent;
        }

        string root = directory?.FullName
            ?? throw new DirectoryNotFoundException("Orchid.Mobile.slnx를 찾을 수 없다.");
        return File.ReadAllText(Path.Combine(root, relativePath)).ReplaceLineEndings("\n");
    }
}
