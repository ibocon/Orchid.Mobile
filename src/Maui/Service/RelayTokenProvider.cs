using Garden.Share;

namespace Orchid.Mobile.Service;

/// <summary>
/// 로그인으로 보관한 액세스 토큰을 릴레이 연결에 공급합니다.
/// </summary>
public static class RelayTokenProvider
{
    /// <summary>
    /// 지금 유효한 액세스 토큰을 가져옵니다. 만료된 토큰은 먼저 갱신합니다.
    /// </summary>
    /// <param name="serviceProvider">인증 서비스를 해석할 서비스 공급자</param>
    /// <returns>액세스 토큰. 로그인하지 않았거나 세션이 끝났으면 null입니다.</returns>
    /// <remarks>릴레이는 싱글턴이고 인증 서비스는 스코프 수명이므로 호출마다 스코프를 만듭니다.</remarks>
    public static async Task<string?> GetAsync(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            // IsLoggedInAsync가 만료를 확인하고 필요하면 갱신한 토큰을 저장소에 넣는다. 저장소는 그 뒤에 읽어야 한다.
            bool isLoggedIn = await scope.ServiceProvider
                .GetRequiredService<IResourceOwnerAuth>()
                .IsLoggedInAsync()
                .ConfigureAwait(false);
            if (!isLoggedIn)
            {
                return null;
            }

            return await scope.ServiceProvider
                .GetRequiredService<ITokenStore>()
                .GetAccessTokenAsync()
                .ConfigureAwait(false);
        }
    }
}
