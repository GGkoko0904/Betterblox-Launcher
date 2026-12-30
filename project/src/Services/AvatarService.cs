using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace BetterBlox.Services;

public sealed record PublicProfile(long Id, string Name, string DisplayName);

internal record OutfitItem(string Name,string Type);
internal record PlayerOutfit(string Rig,OutfitItem[] Items);

internal static class AvatarService
{
    static readonly HttpClient Http = new(new HttpClientHandler
    {
        UseCookies = false, AllowAutoRedirect = false
    }) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 5_000_000 };

    // Only read the local player identity from client events, never chat or other players.
    internal static long LastPlayer(string logs)
    {
        try
        {
            if (!Directory.Exists(logs)) return 0;
            var recent = new DirectoryInfo(logs).EnumerateFiles("*Player*.log")
                .OrderByDescending(f => f.LastWriteTimeUtc).Take(4);
            foreach (var file in recent)
            {
                using var input = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                input.Position = Math.Max(0, input.Length - 6_000_000);
                using var reader = new StreamReader(input);
                long id = 0;
                bool found = false;
                while (reader.ReadLine() is string line)
                {
                    bool notification = line.Contains("[FLog::WindowsLuaApp] Application did receive notification");
                    if (notification && line.Contains("type(DID_LOG_OUT"))
                    {
                        id = 0;
                        found = true;
                        continue;
                    }
                    if (!(notification && line.Contains("type(DID_LOG_IN")) &&
                        !line.Contains("[FLog::GameJoinLoadTime] Report game_join_loadtime:")) continue;
                    var match = Regex.Match(line, @"\buserid""?\s*:\s*""?(\d+)", RegexOptions.IgnoreCase);
                    if (long.TryParse(match.Groups[1].Value, out var value) && value > 0)
                    {
                        id = value;
                        found = true;
                    }
                }
                if (found) return id;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return 0;
    }

    internal static async Task<PlayerOutfit?> Outfit(long id,CancellationToken token)
    {
        try
        {
            using var result=await Http.GetAsync($"https://avatar.roblox.com/v1/users/{id}/avatar",token);
            result.EnsureSuccessStatusCode();
            var data=await result.Content.ReadFromJsonAsync<JsonElement>(token);
            var rig=data.GetProperty("playerAvatarType").GetString();
            if(rig is not ("R15" or "R6"))return null;
            var items=data.GetProperty("assets").EnumerateArray().Take(80).Select(asset=>
                new OutfitItem(asset.GetProperty("name").GetString()??"Item",
                    Regex.Replace(asset.GetProperty("assetType").GetProperty("name").GetString()??"Asset","(?<=[a-z])(?=[A-Z])"," "))).ToArray();
            return new PlayerOutfit(rig,items);
        }
        catch(Exception ex) when(ex is HttpRequestException or JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException or OperationCanceledException)
        {return null;}
    }


    internal static async Task<PublicProfile?> Lookup(string query, CancellationToken token)
    {
        if (long.TryParse(query, out long id) && id > 0)
        {
            using var response = await Http.GetAsync($"https://users.roblox.com/v1/users/{id}", token);
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<PublicProfile>(token);
        }
        query = query.TrimStart('@');
        if (!Regex.IsMatch(query, @"^[A-Za-z0-9_]{2,20}$")) return null;
        using var result = await Http.PostAsJsonAsync("https://users.roblox.com/v1/usernames/users",
            new { usernames = new[] { query }, excludeBannedUsers = true }, token);
        result.EnsureSuccessStatusCode();
        var body = await result.Content.ReadFromJsonAsync<JsonElement>(token);
        var users = body.GetProperty("data");
        return users.GetArrayLength() == 0 ? null : users[0].Deserialize<PublicProfile>(JsonSerializerOptions.Web);
    }

    // Fit the visible figure to the stage regardless of transparent thumbnail margins.
    private static BitmapSource FitAvatar(BitmapSource bitmap)
    {
        if (bitmap.PixelWidth != 720 || bitmap.PixelHeight != 720) return bitmap;
        var pixels = new byte[720 * 720 * 4];
        var rgba = new FormatConvertedBitmap(bitmap, System.Windows.Media.PixelFormats.Bgra32, null, 0);
        rgba.CopyPixels(pixels, 720 * 4, 0);
        int left = 720, top = 720, right = -1, bottom = -1;
        for (int y = 0; y < 720; y++)
        for (int x = 0; x < 720; x++)
        {
            if (pixels[(y * 720 + x) * 4 + 3] < 12) continue;
            left = Math.Min(x, left);
            right = Math.Max(x, right);
            top = Math.Min(y, top);
            bottom = Math.Max(y, bottom);
        }
        if (bottom < top) return bitmap;
        var figure = new CroppedBitmap(bitmap, new System.Windows.Int32Rect(left, top, right - left + 1, bottom - top + 1));
        figure.Freeze();
        return figure;
    }

    internal static async Task<BitmapSource?> Portrait(long id, CancellationToken token)
    {
        try { return await Avatar(id,token,true); }
        catch (Exception) { return null; } // The initial is still available offline.
    }

    internal static async Task<BitmapSource?> Avatar(long id, CancellationToken token, bool portrait=false)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            var url = portrait ? $"https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds={id}&size=150x150&format=Png&isCircular=false"
                : $"https://thumbnails.roblox.com/v1/users/avatar?userIds={id}&size=720x720&format=Png&isCircular=false";
            using var response = await Http.GetAsync(url, token);
            response.EnsureSuccessStatusCode();
            var data = (await response.Content.ReadFromJsonAsync<JsonElement>(token)).GetProperty("data");
            if (data.GetArrayLength() == 0) return null;
            var item = data[0];
            if (item.GetProperty("targetId").GetInt64() != id) return null;
            if (item.GetProperty("state").GetString() == "Pending")
            {
                await Task.Delay(1300, token);
                continue;
            }
            if (!item.TryGetProperty("imageUrl", out var image) ||
                !Uri.TryCreate(image.GetString(), UriKind.Absolute, out var uri) ||
                uri.Scheme != "https" || !uri.Host.EndsWith(".rbxcdn.com", StringComparison.OrdinalIgnoreCase)) return null;
            using var content = await Http.GetAsync(uri, token);
            content.EnsureSuccessStatusCode();
            using var stream = new MemoryStream(await content.Content.ReadAsByteArrayAsync(token));
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return FitAvatar(bitmap);
        }
        return null;
    }
}
