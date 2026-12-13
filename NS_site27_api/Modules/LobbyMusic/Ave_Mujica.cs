using AudioManagerAPI.Defaults;
using AudioManagerAPI.Speakers.State;
using CommandSystem;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NeteaseMusicAPI;
using Newtonsoft.Json.Linq;
using NS_site27_api.Core;
using NS_site27_api.Core.UI.DisplayKit;
using NS_site27_api.Modules.MessageModule;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace NS_site27_api.Modules.LobbyMusic
{
    public enum SongSource
    {
        NeteaseCloud = 0,
        MonsterSiren = 1
    }

    public struct SongReq
    {
        public string id;
        public SongSource source;
        public Player player;

        public SongReq(string id, Player player, SongSource ss = SongSource.NeteaseCloud)
        {
            this.id = id;
            this.player = player;
            source = ss;
        }

        public override bool Equals(object obj)
        {
            return obj is SongReq other && other.id == id && other.player == player;
        }

        public override int GetHashCode()
        {
            return id.GetHashCode();
        }
    }

    public class LobbyMusicConfig : ModuleConfigBase
    {
        public string NeteaseApiBaseUrl { get; set; } = "https://netease-api.mocn.top";
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class OrderSongCommand : ICommand
    {
        public string Command => "orderSong";
        public string[] Aliases => new[] { "os" };
        public string Description => "大厅点歌 (仅网易云ID)，用法: os <歌曲ID> / os <歌曲url>";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count < 1) { response = "需要歌曲ID!"; return false; }
            if (LobbyMusicManager.Instance == null) { response = "点歌系统未初始化"; return false; }
            if (LobbyMusicManager.Instance.AdminOverride && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "管理员已禁止点歌!"; return false; }
            if (Round.IsRoundInProgress && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "回合已开始，禁止点歌!"; return false; }

            LobbyMusicManager.Instance.WaitForProcess.Enqueue(new SongReq(arguments.At(0), Player.Get(sender)));
            response = "点歌请求已提交!";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class OrderSongWYYSearchCommand : ICommand
    {
        public string Command => "osWYYSearch";
        public string[] Aliases => Array.Empty<string>();
        public string Description => "搜索网易云歌曲，用法: osWYYSearch <关键词>";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count < 1) { response = "请输入歌曲名称或关键词!"; return false; }
            if (LobbyMusicManager.Instance == null) { response = "点歌系统未初始化"; return false; }
            if (LobbyMusicManager.Instance.AdminOverride && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "管理员已禁止点歌!"; return false; }
            if (Round.IsRoundInProgress && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "回合已开始，禁止点歌!"; return false; }

            Player player = Player.Get(sender);
            if (player == null) { response = "无法识别玩家"; return false; }

            string keywords = string.Join(" ", arguments);
            _ = LobbyMusicManager.Instance.SearchSongsAsync(player, keywords);
            response = "网易云歌曲搜索中...";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class OrderSongWYYChoiceCommand : ICommand
    {
        public string Command => "osWYYChoice";
        public string[] Aliases => Array.Empty<string>();
        public string Description => "选择网易云搜索结果，用法: osWYYChoice <序号>";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count < 1 || !int.TryParse(arguments.At(0), out int index) || index < 0)
            {
                response = "请输入有效的歌曲序号!";
                return false;
            }
            if (LobbyMusicManager.Instance == null) { response = "点歌系统未初始化"; return false; }
            if (LobbyMusicManager.Instance.AdminOverride && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "管理员已禁止点歌!"; return false; }
            if (Round.IsRoundInProgress && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "回合已开始，禁止点歌!"; return false; }

            Player player = Player.Get(sender);
            if (player == null) { response = "无法识别玩家"; return false; }
            if (!LobbyMusicManager.Instance.TryChooseSearchResult(player, index, out SearchSong song, out response))
            {
                return false;
            }

            LobbyMusicManager.Instance.WaitForProcess.Enqueue(new SongReq(song.id.ToString(), player));
            response = $"已选择: {song.name}(id:{song.id})，点歌请求已提交!";
            return true;
        }
    }

    [CommandHandler(typeof(ClientCommandHandler))]
    public class OrderSongMSRCommand : ICommand
    {
        public string Command => "orderSongMSR";
        public string[] Aliases => new[] { "osMSR" };
        public string Description => "大厅点歌 (仅MSR ID，如 https://monster-siren.hypergryph.com/music/...), 用法: osMSR <歌曲ID>";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count < 1) { response = "需要歌曲ID!"; return false; }
            if (LobbyMusicManager.Instance == null) { response = "点歌系统未初始化"; return false; }
            if (LobbyMusicManager.Instance.AdminOverride && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "管理员已禁止点歌!"; return false; }
            if (Round.IsRoundInProgress && !LobbyMusicManager.Instance.AdminOverrideEnable) { response = "回合已开始，禁止点歌!"; return false; }

			LobbyMusicManager.Instance.WaitForProcess.Enqueue(new SongReq(arguments.At(0), Player.Get(sender), SongSource.MonsterSiren));
            response = "点歌请求已提交!";
            return true;
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class DisOrderSongCommand : ICommand
    {
        public string Command => "DisOrderSong";
        public string[] Aliases => new[] { "Dos" };
        public string Description => "切换全局点歌禁止/允许状态";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (LobbyMusicManager.Instance == null) { response = "点歌系统未初始化"; return false; }
            while (LobbyMusicManager.Instance.WaitForProcess.TryDequeue(out _))
            {
                ;
            }

            LobbyMusicManager.Instance.AdminOverride = !LobbyMusicManager.Instance.AdminOverride;
            response = $"点歌功能已{(LobbyMusicManager.Instance.AdminOverride ? "禁止" : "允许")}";
            LobbyMusicManager.Instance.DestroySpeaker();
            return true;
        }
    }

    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class EnOrderSongCommand : ICommand
    {
        public string Command => "EnOrderSong";
        public string[] Aliases => new[] { "Eos" };
        public string Description => "切换强制允许回合中点歌状态（即使管理员禁止也可用）";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (LobbyMusicManager.Instance == null) { response = "点歌系统未初始化"; return false; }
            LobbyMusicManager.Instance.AdminOverrideEnable = !LobbyMusicManager.Instance.AdminOverrideEnable;
            response = $"强制回合内点歌已{(LobbyMusicManager.Instance.AdminOverrideEnable ? "允许" : "禁止")}";
            return true;
        }
    }

    public class LobbyMusicManager
    {
        public static LobbyMusicManager Instance { get; set; }

        public bool AdminOverride { get; set; }
        public bool AdminOverrideEnable { get; set; }
        public readonly ConcurrentQueue<SongReq> WaitForProcess = new();
        private readonly ConcurrentDictionary<string, List<SearchSong>> _searchResults = new();

        public SongReq _processing;
        public CoroutineHandle _processor;
        public CancellationTokenSource _cts;
        public bool _readyToNext = true;
        public int sessionId = 0;

        public List<LrcLine> _lrcLines;
        public float _songStartTime;
        public float current;
        public CoroutineHandle monitor;

        public string CurrentSongName { get; set; }
        public double TotalTime { get; set; }

        public readonly List<string> _tempFiles = new();
        public readonly NeteaseAPI _api;

        public LobbyMusicManager(string neteaseApiBaseUrl)
        {
            _api = new NeteaseAPI(neteaseApiBaseUrl);
        }

        public struct LrcLine
        {
            public float Time;
            public string Text;
        }

        public void Init()
        {
            Instance = this;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundRestarted += OnRestartingRound;
            _cts = new CancellationTokenSource();
        }

        public void Cleanup()
        {
            if (_processor.IsRunning)
            {
                _ = Timing.KillCoroutines(_processor);
            }

            _searchResults.Clear();
            Instance = null;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundRestarted -= OnRestartingRound;
            _cts?.Cancel();
            _cts?.Dispose();
            DestroySpeaker();
            foreach (string file in _tempFiles)
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
            _tempFiles.Clear();
        }

        public void OnRoundStarted()
        {
            _searchResults.Clear();
            DestroySpeaker();
        }

        public void OnRestartingRound()
        {
            _searchResults.Clear();
            _readyToNext = true;
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            DestroySpeaker();
            foreach (string file in _tempFiles)
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
            _tempFiles.Clear();
        }

        public void OnWaitingForPlayers()
        {
            OnRestartingRound();
            if (_processor.IsRunning)
            {
                _ = Timing.KillCoroutines(_processor);
            }

            _processor = Timing.RunCoroutine(ProcessQueue());
            AdminOverride = false;
            AdminOverrideEnable = false;
        }


        public IEnumerator<float> MonitorPlaybackEnd()
        {
            int currentSid = sessionId;
            while (sessionId == currentSid && TotalTime > 0)
            {
                yield return Timing.WaitForSeconds(0.5f);
                SpeakerState state = DefaultAudioManager.Instance.GetSessionState(currentSid);
                if (state?.PhysicalSpeaker is DefaultSpeakerToyAdapter adapter)
                {
                    float pos = adapter.GetPlaybackPosition();
                    current = pos;
                    if (Time.time - _songStartTime >= (float)TotalTime + 0.5f)
                    {
                        foreach (string file in _tempFiles)
                        {
                            if (File.Exists(file))
                            {
                                File.Delete(file);
                            }
                        }
                        _tempFiles.Clear();
                        DestroySpeaker();
                        yield break;
                    }
                }
                else
                {
                    DestroySpeaker();
                    yield break;
                }
                foreach (Player player in Player.ReadyList)
                {
                    if (player.Role == PlayerRoles.RoleTypeId.None)
                    {
                        player.ReferenceHub.roleManager.ServerSetRole(PlayerRoles.RoleTypeId.Tutorial, PlayerRoles.RoleChangeReason.None, PlayerRoles.RoleSpawnFlags.UseSpawnpoint);
                        _ = Timing.CallDelayed(0.2f, () =>
                        {
                            player.ReferenceHub.roleManager.ServerSetRole(PlayerRoles.RoleTypeId.Spectator, PlayerRoles.RoleChangeReason.None);

                        });
                    }
                }

            }
        }

        public void DestroySpeaker()
        {
            StopLyrics();
            if (sessionId != 0)
            {
                DefaultAudioManager.Instance.StopAudio(sessionId);
                sessionId = 0;

            }
            if (monitor.IsRunning)
            {
                _ = Timing.KillCoroutines(monitor);
            }

            TotalTime = 0;
            _readyToNext = true;
        }

        public bool SongPlayable => !(Round.IsRoundEnded || Round.IsRoundStarted) || AdminOverrideEnable;

        public async Task SearchSongsAsync(Player player, string keywords)
        {
            _searchResults.TryRemove(player.UserId, out _);
            try
            {
                List<SearchSong> songs = await _api.SearchMusic(keywords);
                if (songs.Count == 0)
                {
                    player.SendConsoleMessage($"没有找到与“{keywords}”匹配的歌曲。", "yellow");
                    player.AddHint("SearchResult", 5f, $"搜索失败", "Failed!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Medium);

                    return;
                }

                _searchResults[player.UserId] = songs;
                var message = new System.Text.StringBuilder($"网易云搜索结果（共 {songs.Count} 首，序号从 0 开始）：");
                _ = message.AppendLine();
                for (int i = 0; i < songs.Count; i++)
                {
                    SearchSong song = songs[i];
                    string artists = song.artists == null || song.artists.Count == 0
                        ? "未知歌手"
                        : string.Join("/", song.artists.ConvertAll(artist => artist.name));
                    string album = song.album?.name ?? "未知专辑";
                    _ = message.AppendLine($"{i}. {song.name} - {artists} [{album}] (ID: {song.id})");
                }

                _ = message.Append("使用 .osWYYChoice <序号> 选择歌曲");
                player.SendConsoleMessage(message.ToString(), "yellow");
                player.AddHint("SearchResult", 5f, $"搜索完成!打开控制台看结果!","Done!",Color.green,PriorityLevel.Medium);
            }
            catch (Exception ex)
            {
                Logger.Error($"网易云歌曲搜索失败（关键词: {keywords}）: {ex}");
                player.SendConsoleMessage("网易云歌曲搜索失败，请稍后重试。", "red");
                    player.AddHint("SearchResult", 5f, $"搜索失败", "Failed!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Medium);
            }
        }

        public bool TryChooseSearchResult(Player player, int index, out SearchSong song, out string response)
        {
            song = null;
            if (!_searchResults.TryGetValue(player.UserId, out List<SearchSong> songs))
            {
                response = "没有可选择的搜索结果，请先使用 .osWYYSearch 搜索歌曲。";
                return false;
            }

            if (index >= songs.Count)
            {
                response = $"序号超出范围，请选择 0 到 {songs.Count - 1}。";
                return false;
            }

            if (!_searchResults.TryRemove(player.UserId, out _))
            {
                response = "搜索结果已失效，请重新搜索。";
                return false;
            }

            song = songs[index];
            response = null;
            return true;
        }

        public IEnumerator<float> ProcessQueue()
        {
            Logger.Info("start!");
            while (true)
            {
                yield return Timing.WaitForSeconds(0.4f);
                if (SongPlayable && _readyToNext && WaitForProcess.TryDequeue(out _processing))
                {
                    if (!long.TryParse(_processing.id, out long songId))
                    {
                        _processing.player?.SendConsoleMessage($"歌曲ID无效: {_processing.id}", "yellow");
                        continue;
                    }
                    _readyToNext = false;
                    _ = ProcessSongAsync(songId);
                }
            }
        }

        public async Awaitable ProcessSongAsync(long songId)
        {
            int retries = 2;
            CancellationToken ct = _cts.Token;
            await Awaitable.BackgroundThreadAsync();

            while (retries >= 0)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    Logger.Info($"正在加载歌曲 {songId}");
                    _processing.player?.SendConsoleMessage($"歌曲加载中 - 解析... ({songId})", "yellow");
                    _processing.player?.AddHint("SongPlayProcessing", 3f, $"歌曲 {songId} 开始解析", PriorityLevel.Lowest);

                    string downloadUrl = null;
                    string songName = null;
                    string lrcContent = null;

                    if (_processing.source == SongSource.NeteaseCloud)
                    {
                        Task<Result<SongUrlResponse>> urlTask = _api.GetSongUrl(songId, NeteaseMusicAPI.QualityLevel.STANDARD, new Dictionary<string, string>());
                        Task<Result<SongDetailResponse>> detailTask = _api.GetSongDetail(songId);
                        await Task.WhenAll(urlTask, detailTask);

                        Result<SongUrlResponse> urlResult = await urlTask;
                        Result<SongDetailResponse> detailResult = await detailTask;

                        if (urlResult.exception != null)
                        {
                            Logger.Info($"获取歌曲URL失败: {urlResult.exception}");
                            _processing.player?.SendConsoleMessage("获取歌曲链接失败", "red");
                            _readyToNext = true; _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {songId} 获取歌曲链接失败!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                            retries--;
                            continue;
                        }

                        if (urlResult.result?.data?.Count > 0 && detailResult.result?.songs?.Count > 0)
                        {
                            downloadUrl = urlResult.result.data[0].url;
                            songName = detailResult.result.songs[0].name;

                            LyricResponse lyricResult = await _api.GetLyric(songId, new());
                            if (lyricResult?.code == 200 && !string.IsNullOrEmpty(lyricResult.lrc?.lyric))
                            {
                                lrcContent = lyricResult.lrc.lyric;
                            }
                        }
                        else
                        {
                            Logger.Error($"网易云 API 未返回歌曲链接或详情: {songId}");
                            _processing.player?.SendConsoleMessage("歌曲链接或详情获取失败", "red");
                            _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {songId} 链接或详情获取失败!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                            _readyToNext = true;
                            return;
                        }
                    }
                    else
                    {
                        string apiUrl = $"https://monster-siren.hypergryph.com/api/song/{songId}";
                        using var http = new HttpClient();
                        string response = await http.GetStringAsync(apiUrl);
                        var json = JObject.Parse(response);
                        JToken data = json["data"];
                        if (data == null)
                        {
                            Logger.Error($"MSR 歌曲数据为空: {songId}");
                            _processing.player?.SendConsoleMessage("歌曲数据获取失败", "red");
                            _readyToNext = true; _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {songId} 数据获取失败!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                            _readyToNext = true;
                            return;
                        }

                        songName = data["name"]?.ToString() ?? "未知";
                        downloadUrl = data["sourceUrl"]?.ToString();
                        string lyricUrl = data["lyricUrl"]?.ToString();

                        if (string.IsNullOrEmpty(downloadUrl))
                        {
                            _processing.player?.SendConsoleMessage("该歌曲无播放链接", "red");
                            _readyToNext = true; _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {songId} 无播放链接!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                            _readyToNext = true;
                            return;
                        }

                        if (!string.IsNullOrEmpty(lyricUrl))
                        {
                            try { lrcContent = await http.GetStringAsync(lyricUrl); }
                            catch { }
                        }
                    }

                    _processing.player?.SendConsoleMessage("解析完成，准备下载", "green");
                    _processing.player?.AddHint("SongPlayProcessing", 3f, $"歌曲 {songId} 解析完成", PriorityLevel.Lowest);
                    await StartPlayback(downloadUrl, songName, lrcContent, ct);
                    return;
                }
                catch (OperationCanceledException)
                {
                    Logger.Info($"歌曲 {songId} 被取消");
                    _processing.player?.SendConsoleMessage("点歌已被取消", "yellow");
                    _readyToNext = true; _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {songId} 加载被取消!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);

                    return;
                }
                catch (Exception ex)
                {
                    Logger.Error($"处理歌曲 {songId} 时出错: {ex}");
                    if (retries == 0)
                    {
                        _processing.player?.SendConsoleMessage($"歌曲加载失败: {ex.Message}", "red");
                        _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {songId} 播放准备失败! 详情查看控制台", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                        _readyToNext = true;
                        return;
                    }
                    retries--;
                    await Awaitable.WaitForSecondsAsync(1f);
                }
            }
        }
        public async Awaitable StartPlayback(string url, string name, string lrc, CancellationToken ct)
        {
            await Awaitable.BackgroundThreadAsync();
            if (string.IsNullOrEmpty(url))
            {
                _processing.player?.SendConsoleMessage("歌曲链接无效", "red");
                _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {name} 歌曲链接无效!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                _readyToNext = true;
                return;
            }


            string tempFile = Path.GetTempFileName();
            var guid = Guid.NewGuid();
            string tempOggFile = Path.Combine(Path.GetTempPath(), $"{guid}.ogg");
            try
            {
                Logger.Info($"开始下载: {name}");
                _processing.player?.SendConsoleMessage("歌曲下载中...", "green");
                _processing.player?.AddHint("SongPlayProcessing", 3f, $"歌曲 {name} 下载中", PriorityLevel.Lowest);

                using (var httpClient = new HttpClient())
                {
                    using HttpResponseMessage response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                    _ = response.EnsureSuccessStatusCode();
                    using FileStream fileStream = File.OpenWrite(tempFile);
                    await response.Content.CopyToAsync(fileStream);
                }

                ct.ThrowIfCancellationRequested();

                Logger.Info($"Loading {_processing.id} - decoding");
                _processing.player?.SendConsoleMessage("歌曲加载 - 解码中", "green");
                _processing.player?.AddHint("SongPlayProcessing", 3f, $"歌曲 {name} 解码中", PriorityLevel.Lowest);

                ct.ThrowIfCancellationRequested();
                using var reader = new AudioFileReader(tempFile);

                ISampleProvider provider = reader;

                if (reader.WaveFormat.Channels == 2)
                {
                    provider = new StereoToMonoSampleProvider(provider)
                    {
                        LeftVolume = 0.5f,
                        RightVolume = 0.5f
                    };
                }
                else if (reader.WaveFormat.Channels > 2)
                {
                    throw new NotSupportedException(
                        $"Unsupported channel count {reader.WaveFormat.Channels}");
                }

                if (reader.WaveFormat.SampleRate != 48000)
                {
                    provider = new WdlResamplingSampleProvider(
                        provider,
                        48000);
                }
                TotalTime = reader.TotalTime.TotalSeconds;
                WaveFileWriter.CreateWaveFile16(
    tempOggFile,
    provider);
                _tempFiles.Add(tempOggFile);
                _tempFiles.Add(tempFile);

                await Awaitable.MainThreadAsync();
                ct.ThrowIfCancellationRequested();

                if (!SongPlayable)
                {
                    _processing.player?.SendConsoleMessage("播放被阻止（当前禁止点歌）", "red");
                    _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {name} 播放被阻止!（当前禁止点歌）", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                    _readyToNext = true;
                    return;
                }
                DefaultAudioManager.Instance.RegisterAudio(guid.ToString(), () => File.OpenRead(tempOggFile));
                sessionId = DefaultAudioManager.Instance.PlayGlobalAudio(guid.ToString(), queue: false, fadeInDuration: 0, volume: 0.8f, validPlayersFilter: (p) => p.IsReady);
                CurrentSongName = name;
                _songStartTime = Time.time;
                StartLyrics(lrc);
                _ = Timing.CallDelayed(0.4f, () =>
                {
                    if (ct.IsCancellationRequested || !SongPlayable)
                    {
                        DestroySpeaker();
                        _readyToNext = true;
                        return;
                    }
                    if (sessionId != 0)
                    {
                        monitor = Timing.RunCoroutine(MonitorPlaybackEnd(), Segment.LateUpdate);
                    }

                    Logger.Info($"歌曲播放开始: {name}");
                    _processing.player?.AddHint("SongPlayStart", 3f, $"歌曲 {name} 播放成功!", PriorityLevel.Low);
                    _processing.player?.SendConsoleMessage("歌曲播放成功!", "green");

                });
            }
            catch (OperationCanceledException)
            {
                await Awaitable.MainThreadAsync();
                Logger.Info($"歌曲 {name} 加载被取消");
                _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {name} 加载被取消!", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                _readyToNext = true;
                throw;
            }
            catch (Exception ex)
            {
                await Awaitable.MainThreadAsync();
                Logger.Error($"播放准备失败: {ex}");
                _processing.player?.SendConsoleMessage($"播放失败: {ex.Message}", "red");
                _processing.player?.AddHint("SongPlayFailed", 3f, $"歌曲 {name} 播放准备失败! 详情查看控制台", NoticeCircleColor: Color.red, Priority: PriorityLevel.Low);
                _readyToNext = true;
                throw;
            }
        }

        public List<LrcLine> ParseLrc(string lrcContent)
        {
            var lines = new List<LrcLine>();
            if (!string.IsNullOrEmpty(lrcContent))
            {
                var regex = new System.Text.RegularExpressions.Regex(@"\[(\d{2}):(\d{2})\.(\d{2,3})\](.*)");
                foreach (string line in lrcContent.Split('\n'))
                {
                    Match match = regex.Match(line);
                    if (!match.Success)
                    {
                        continue;
                    }

                    int min = int.Parse(match.Groups[1].Value);
                    int sec = int.Parse(match.Groups[2].Value);
                    int ms = int.Parse(match.Groups[3].Value.PadRight(3, '0'));
                    float time = (min * 60) + sec + (ms / 1000f);
                    string text = match.Groups[4].Value.Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        lines.Add(new LrcLine { Time = time, Text = text });
                    }
                }
                lines.Sort((a, b) => a.Time.CompareTo(b.Time));
            }
            else
            {
                lines.Add(new LrcLine { Text = "无字幕", Time = 0 });
            }
            return lines;
        }

        public void StartLyrics(string lrcContent)
        {
            try
            {
                StopLyrics();
                _lrcLines = ParseLrc(lrcContent);
                foreach (Player item in Player.ReadyList)
                {
                    item.AddLayer("lyDisplay");
                }
            }
            catch (Exception e)
            {
                Logger.Error(e);
            }
        }

        public void StopLyrics()
        {
            _lrcLines = null;
            foreach (Player item in Player.ReadyList)
            {
                item.RemoveLayer("lyDisplay");
            }
        }

        public string GetSourceName()
        {
            return _processing.source switch
            {
                SongSource.NeteaseCloud => "网易云",
                SongSource.MonsterSiren => "塞壬唱片",
                _ => "未知"
            };
        }

        public static string FormatTime(float seconds)
        {
            int min = (int)(seconds / 60);
            int sec = (int)(seconds % 60);
            return $"{min:D2}:{sec:D2}";
        }

    }

    public class LobbyMusicModule : ModuleBase<LobbyMusicConfig>
    {
        public override string ModuleName => "LobbyMusic";
        public LobbyMusicManager _manager;

        public override void OnEnable()
        {
            _manager = new LobbyMusicManager(Config.NeteaseApiBaseUrl);
            _manager.Init();
        }

        public override void OnDisable()
        {
            _manager?.Cleanup();
        }
    }
}