using ShiroBot.SDK.Core;
using ShiroBot.SDK.Models;
using ShiroBot.SDK.Plugin;
using Shirobot.Plugin.KotoSub.Features.Commands;

[assembly: RequiresShiroBotPackage("shirobot.model.qq", MinimumVersion = "1.0.0")]

namespace Shirobot.Plugin.KotoSub;

[BotPlugin(
    "Shirobot.Plugin.KotoSub",
    Name = "KotoSub",
    Version = "0.3.3",
    Description = "订阅推送插件，支持 RSS / Atom 等订阅源。",
    Author = "PVPGOOD",
    GithubRepo = "ShirokaProject/Shirobot.Plugin.KotoSub",
    Models = [],
    Category = PluginCategory.Integration,
    SharedAssemblies = "ShiroBot.Model.QQ")]
public sealed class KotoSubPlugin : PluginBase<KotoSubConfig>
{
    private KotoSubConfig _config = new();
    private HttpClient? _http;
    private HttpClient? _feedHttp;
    private StateStore? _store;
    private KotoSubComposition? _app;
    private readonly SemaphoreSlim _reloadLock = new(1, 1);
    private readonly object _clientLock = new();
    private readonly List<HttpClient> _retiredClients = [];
    private string? _activeProxy;

    public override string Name => "KotoSub";

    protected override Task OnConfigChangedAsync(KotoSubConfig previous, KotoSubConfig current, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _config = current;
        ApplyProxyIfChanged(current.Proxy);
        BotLog.Info("[KotoSub] 配置已热重载。");
        return Task.CompletedTask;
    }

    protected override void ConfigureRoutes()
    {
        DirectCommands.MapWhen(IsCommand, message => _app is { } app && _config.Enabled
            ? app.Router.HandleDirectAsync(message) : Task.CompletedTask);
        GroupCommands.MapWhen(IsCommand, message => _app is { } app && _config.Enabled
            ? app.Router.HandleGroupAsync(message) : Task.CompletedTask);
        Events.Map<MessageEvent>(message =>
        {
            _app?.Dispatcher.RegisterIncoming(message);
            return Task.CompletedTask;
        });
    }

    protected override Task LoadAsync()
    {
        BotLog.Info("[KotoSub] 开始初始化。");

        _config = Settings;
        Context.Config.Save(_config);

        _store = new StateStore(Path.GetDirectoryName(Context.Config.ConfigPath) ?? AppContext.BaseDirectory);
        var state = _store.Load();
        ApplyProxyIfChanged(_config.Proxy);

        _app = KotoSubComposition.Create(new CompositionOptions(
            Context, () => _config, SaveConfig, ReloadAsync,
            () => _http ?? throw new InvalidOperationException("KotoSub HTTP 客户端尚未初始化。"),
            () => _feedHttp ?? throw new InvalidOperationException("KotoSub HTTP 客户端尚未初始化。"),
            _store, state, Context.Render));
        _app.Poll.Start();

        BotLog.Success(
            $"[KotoSub] 初始化完成。feeds={state.Targets.Count}, groups={state.GroupSubs.Count}, " +
            $"friends={state.FriendSubs.Count}, interval={_config.DefaultIntervalSeconds}s");

        if (!_config.Enabled)
            BotLog.Warning("[KotoSub] 插件未启用，请在 config.toml 中将 enabled 设为 true。");

        return Task.CompletedTask;
    }

    protected override async Task OnUnloadAsync()
    {
        await _reloadLock.WaitAsync();
        try
        {
            if (_app is not null)
            {
                if (!await _app.Poll.StopAsync())
                {
                    BotLog.Warning("[KotoSub] 有检查任务未结束，本次卸载跳过最终保存和资源释放，避免写入过期状态。");
                    return;
                }

                try
                {
                    _app.Persister.PersistSync();
                }
                catch (Exception ex)
                {
                    BotLog.Error($"[KotoSub] 卸载时保存状态失败: {ex}");
                }

                _app.Dispose();
                _app = null;
            }

            lock (_clientLock)
            {
                _http?.Dispose();
                _http = null;
                _feedHttp?.Dispose();
                _feedHttp = null;
                foreach (var client in _retiredClients) client.Dispose();
                _retiredClients.Clear();
                _activeProxy = null;
            }
            BotLog.Info("[KotoSub] 已卸载。");
        }
        finally
        {
            _reloadLock.Release();
        }
    }

    private static bool IsCommand(MessageEvent message) => SubCommandRouter.IsCommand(message.GetPlainText());

    private async Task ReloadAsync()
    {
        if (_app is null || _store is null) return;

        await _reloadLock.WaitAsync();
        try
        {
            if (!await _app.Poll.StopAsync())
                throw new TimeoutException("检查任务仍在运行，稍后再执行 reload。");

            try
            {
                var config = Context.Config.Load<KotoSubConfig>();
                _app.Reload(_store.Load());
                _config = config;
            }
            finally
            {
                _app.Poll.Start();
            }
        }
        finally
        {
            _reloadLock.Release();
        }

        BotLog.Info("[KotoSub] reload 完成，订阅和运行状态已加载并重新建立基线。");
    }

    private void SaveConfig(KotoSubConfig updated)
    {
        _config = updated;
        ApplyProxyIfChanged(updated.Proxy);
        Context.Config.Save(_config);
    }

    /// <summary>Swaps in clients for a changed proxy without interrupting the poll loop; old clients stay alive for in-flight requests.</summary>
    private void ApplyProxyIfChanged(string? proxy)
    {
        if (!ProxyHttpClientFactory.TryValidate(proxy, out var normalized))
        {
            BotLog.Warning($"[KotoSub] 代理地址无效，已改用系统默认代理: {proxy}");
            normalized = string.Empty;
        }

        lock (_clientLock)
        {
            if (string.Equals(normalized, _activeProxy, StringComparison.Ordinal)) return;

            var nextHttp = ProxyHttpClientFactory.CreateClient(normalized, allowAutoRedirect: true);
            var nextFeedHttp = ProxyHttpClientFactory.CreateClient(normalized, allowAutoRedirect: false);
            if (_http is not null) _retiredClients.Add(_http);
            if (_feedHttp is not null) _retiredClients.Add(_feedHttp);
            _http = nextHttp;
            _feedHttp = nextFeedHttp;
            _activeProxy = normalized;
        }

        BotLog.Info(normalized.Length == 0
            ? "[KotoSub] 已使用系统默认代理。"
            : "[KotoSub] HTTP 代理配置已应用。");
    }
}
