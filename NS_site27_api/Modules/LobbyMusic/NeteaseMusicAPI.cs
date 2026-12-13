using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Encoding = System.Text.Encoding;

namespace NeteaseMusicAPI
{
    public enum QualityLevel
    {
        STANDARD, EXHIGH, LOSSLESS, HIRES, SKY, JYEFFECT, JYMASTER, DOLBY
    }

    public class APIConstants
    {
        public static readonly byte[] AES_KEY = Encoding.UTF8.GetBytes("e82ckenh8dichen8");
        public static readonly string USER_AGENT = "Mozilla/5.0 (Windows NT 10.0; WOW64) AppleWebKit/537.36 (KHTML, like Gecko) Safari/537.36 Chrome/91.0.4472.164 NeteaseMusicDesktop/2.10.2.200154";
        public static readonly string REFERER = "https://music.163.com/";

        public const string SONG_URL_V1 = "/song/url/v1";
        public const string SONG_DETAIL_V3 = "/song/detail";
        public const string LYRIC_API = "/lyric";
        public const string SEARCH_API = "/search";
        public static readonly string PLAYLIST_DETAIL_API = "https://music.163.com/api/v6/playlist/detail";
        public static readonly string ALBUM_DETAIL_API = "https://music.163.com/api/v1/album/";
        public static readonly string QR_UNIKEY_API = "https://interface3.music.163.com/eapi/login/qrcode/unikey";
        public static readonly string QR_LOGIN_API = "https://interface3.music.163.com/eapi/login/qrcode/client/login";

        public static readonly Dictionary<string, string> DEFAULT_CONFIG = new()
        {
            {"os", "pc"},
            {"appver", ""},
            {"osver", ""},
            {"deviceId", "pyncm!"}
        };

        public static readonly Dictionary<string, string> DEFAULT_COOKIES = new()
        {
            {"os", "pc"},
            {"appver", ""},
            {"osver", ""},
            {"deviceId", "pyncm!"}
        };
    }

    public class CryptoUtils
    {
        public static string HexDigest(byte[] data)
        {
            StringBuilder sb = new();
            foreach (byte b in data)
            {
                _ = sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }

        public static byte[] HashDigest(string text)
        {
            using MD5 md5 = MD5.Create();
            return md5.ComputeHash(Encoding.UTF8.GetBytes(text));
        }

        public static string HashHexDigest(string text)
        {
            return HexDigest(HashDigest(text));
        }

        public static string EncryptParams(string url, object payload)
        {
            string urlPath = new Uri(url).AbsolutePath.Replace("/eapi/", "/api/");
            string payloadJson = JsonConvert.SerializeObject(payload);
            string digest = HashHexDigest($"nobody{urlPath}use{payloadJson}md5forencrypt");
            string paramsStr = $"{urlPath}-36cd479b6b5-{payloadJson}-36cd479b6b5-{digest}";
            byte[] encrypted = AESEncryptECB(Encoding.UTF8.GetBytes(paramsStr), APIConstants.AES_KEY);
            return HexDigest(encrypted);
        }

        private static byte[] AESEncryptECB(byte[] toEncrypt, byte[] key)
        {
            using Aes aes = Aes.Create();
            aes.Key = key;
            aes.Mode = CipherMode.ECB;
            aes.Padding = PaddingMode.PKCS7;

            using ICryptoTransform encryptor = aes.CreateEncryptor();
            return encryptor.TransformFinalBlock(toEncrypt, 0, toEncrypt.Length);
        }
    }

    public class APIException : Exception
    {
        public APIException(string message) : base(message) { }
    }

    public class SongUrlResponse
    {
        public List<SongUrlData> data { get; set; }
        public int code { get; set; }
    }

    public class SongUrlData
    {
        public long id { get; set; }
        public string url { get; set; }
        public int br { get; set; }
        public long size { get; set; }
        public string md5 { get; set; }
        public int code { get; set; }
        public int expi { get; set; }
        public string type { get; set; }
        public double gain { get; set; }
        public double peak { get; set; }
        public double closedGain { get; set; }
        public double closedPeak { get; set; }
        public int fee { get; set; }
        public object uf { get; set; }
        public int payed { get; set; }
        public int flag { get; set; }
        public bool canExtend { get; set; }
        public object freeTrialInfo { get; set; }
        public string level { get; set; }
        public string encodeType { get; set; }
        public object channelLayout { get; set; }
        public FreeTrialPrivilege freeTrialPrivilege { get; set; }
        public FreeTimeTrialPrivilege freeTimeTrialPrivilege { get; set; }
        public int urlSource { get; set; }
        public int rightSource { get; set; }
        public object podcastCtrp { get; set; }
        public object effectTypes { get; set; }
        public int time { get; set; }
        public object message { get; set; }
        public object levelConfuse { get; set; }
        public object accompany { get; set; }
        public int sr { get; set; }
        public object auEff { get; set; }
        public object immerseType { get; set; }
        public int beatType { get; set; }
        public string musicId { get; set; }
    }
    public class FreeTrialPrivilege
    {
        public bool resConsumable { get; set; }
        public bool userConsumable { get; set; }
        public object listenType { get; set; }
        public object cannotListenReason { get; set; }
        public object playReason { get; set; }
        public object freeLimitTagType { get; set; }
    }

    public class FreeTimeTrialPrivilege
    {
        public bool resConsumable { get; set; }
        public bool userConsumable { get; set; }
        public int type { get; set; }
        public int remainTime { get; set; }
    }
    public class SongDetailResponse
    {
        public int code { get; set; }
        public List<SongDetail> songs { get; set; }
    }

    public class SongDetail
    {
        public long id { get; set; }
        public string name { get; set; }
        public List<Artist> ar { get; set; }
        public Album al { get; set; }
    }

    public class Artist
    {
        public string name { get; set; }
    }

    public class Album
    {
        public string name { get; set; }
        public string picUrl { get; set; }
    }

    public class LyricResponse
    {
        public int code { get; set; }
        public LyricInfo lrc { get; set; }
    }

    public class LyricInfo
    {
        public string lyric { get; set; }
    }

    public class SearchResult
    {
        public int code { get; set; }
        public SearchData result { get; set; }
    }

    public class SearchData
    {
        public List<SearchSong> songs { get; set; }
    }

    public class SearchSong
    {
        public long id { get; set; }
        public string name { get; set; }
        public List<Artist> artists { get; set; }
        public Album album { get; set; }
    }
    public class Result<T>
    {
        public Exception exception { get; set; }
        public T result { get; set; }
        public Result(Exception exception)
        {
            this.exception = exception;
        }
        public Result(T result)
        {
            this.result = result;
        }
    }
    public class NeteaseAPI
    {
        private readonly HttpClient httpClient;
        private readonly string baseUrl;

        public NeteaseAPI(string baseUrl)
        {
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri parsedBaseUrl) ||
                (parsedBaseUrl.Scheme != Uri.UriSchemeHttp && parsedBaseUrl.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("网易云 API 地址必须是有效的 HTTP 或 HTTPS 根地址", nameof(baseUrl));
            }

            this.baseUrl = parsedBaseUrl.AbsoluteUri.TrimEnd('/');
            httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("User-Agent", APIConstants.USER_AGENT);
            httpClient.DefaultRequestHeaders.Add("Referer", APIConstants.REFERER);
        }

        private string BuildUrl(string path)
        {
            return $"{baseUrl}{path}";
        }

        private async Task<T> GetAsync<T>(string url)
        {
            using HttpResponseMessage response = await httpClient.GetAsync(url);
            _ = response.EnsureSuccessStatusCode();
            string responseText = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<T>(responseText) ?? throw new APIException("网易云 API 返回了空响应");
        }

        public async Task<Result<SongUrlResponse>> GetSongUrl(long songId, QualityLevel quality, Dictionary<string, string> cookies)
        {
            try
            {
                string level = Uri.EscapeDataString(quality.ToString().ToLowerInvariant());
                SongUrlResponse result = await GetAsync<SongUrlResponse>(BuildUrl($"{APIConstants.SONG_URL_V1}?id={songId}&level={level}&encodeType=flac"));
                return result.code != 200
                    ? new Result<SongUrlResponse>(new APIException($"获取歌曲URL失败: {result.code}"))
                    : new Result<SongUrlResponse>(result);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return new Result<SongUrlResponse>(e);
            }
        }

        public async Task<Result<SongDetailResponse>> GetSongDetail(long songId)
        {
            try
            {
                SongDetailResponse result = await GetAsync<SongDetailResponse>(BuildUrl($"{APIConstants.SONG_DETAIL_V3}?ids={songId}"));
                return result.code != 200
                    ? throw new APIException($"获取歌曲详情失败: {result.code}")
                    : new Result<SongDetailResponse>(result);
            }
            catch (Exception e)
            {
                throw new APIException($"获取歌曲详情失败: {e.Message}");
            }
        }

        public async Task<LyricResponse> GetLyric(long songId, Dictionary<string, string> cookies)
        {
            try
            {
                LyricResponse result = await GetAsync<LyricResponse>(BuildUrl($"{APIConstants.LYRIC_API}?id={songId}"));
                return result.code != 200
                    ? throw new APIException($"获取歌词失败: {result.code}")
                    : result;
            }
            catch (Exception e)
            {
                throw new APIException($"获取歌词失败: {e.Message}");
            }
        }

        public async Task<List<SearchSong>> SearchMusic(string keywords, int limit = 10)
        {
            try
            {
                string query = Uri.EscapeDataString(keywords);
                SearchResult result = await GetAsync<SearchResult>(BuildUrl($"{APIConstants.SEARCH_API}?keywords={query}&limit={limit}"));
                return result.result?.songs ?? new List<SearchSong>();
            }
            catch (Exception e)
            {
                throw new APIException($"搜索失败: {e.Message}");
            }
        }

        public string GetPicUrl(long? picId, int size = 300)
        {
            if (!picId.HasValue)
            {
                return "";
            }

            string encId = NetEaseEncryptId(picId.Value.ToString());
            return $"https://p3.music.126.net/{encId}/{picId}.jpg?param={size}y{size}";
        }

        private string NetEaseEncryptId(string idStr)
        {
            char[] magic = "3go8&$8*3*3h0k(2)2".ToCharArray();
            char[] songId = idStr.ToCharArray();

            for (int i = 0; i < songId.Length; i++)
            {
                songId[i] = (char)(songId[i] ^ magic[i % magic.Length]);
            }

            string m = new(songId);
            using MD5 md5 = MD5.Create();
            byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(m));
            string result = Convert.ToBase64String(hash);
            result = result.Replace('/', '_').Replace('+', '-');
            return result;
        }

    }

}