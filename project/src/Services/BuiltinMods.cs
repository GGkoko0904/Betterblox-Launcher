using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BetterBlox.Models;

namespace BetterBlox.Services;

public record BuiltinMod(string Id, string Category, string Name);

// Встроенные моды меняют только картинки и звуки; оригиналы сохраняются перед заменой.
public static class BuiltinMods
{
    public static readonly BuiltinMod[] All =
    {
        new("snd_steps", "Звуки", "Тихие шаги"),
        new("snd_jump", "Звуки", "Тихие прыжки"),
        new("snd_death", "Звуки", "8-битная смерть"),
        new("snd_boom", "Звуки", "Тихие взрывы"),
        new("snd_fall", "Звуки", "Тихое падение"),
        new("snd_jump8", "Звуки", "8-битный прыжок"),
        new("snd_beep", "Звуки", "Бип на ползунке"),
        new("ui_dot", "Интерфейс", "Прицел-точка (Shift Lock)"),
        new("ui_cross", "Интерфейс", "Зелёный крест (Shift Lock)"),
        new("ui_loading", "Интерфейс", "Голубая загрузка"),
        new("ui_ring", "Интерфейс", "Прицел-кольцо"),
        new("ui_reddot", "Интерфейс", "Красная точка"),
        new("ui_diamond", "Интерфейс", "Жёлтый ромб"),
        new("ui_loadpink", "Интерфейс", "Розовая загрузка"),
        new("ui_loaddots", "Интерфейс", "Загрузка точками"),
        new("misc_moon", "Прочее", "Синяя луна"),
        new("misc_sun", "Прочее", "Розовое солнце"),
        new("misc_slider", "Прочее", "Тихий ползунок громкости"),
        new("misc_redmoon", "Прочее", "Красная луна"),
        new("misc_greenmoon", "Прочее", "Зелёная луна"),
        new("misc_goldsun", "Прочее", "Золотое солнце"),
        new("misc_cyansun", "Прочее", "Голубое солнце"),
        new("misc_squaremoon", "Прочее", "Квадратная луна"),
    };

    private static readonly Assembly Asm = typeof(BuiltinMods).Assembly;

    internal static string BackupRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BetterBlox", "Backups", "Builtin");

    // Пары (имя встроенного ресурса, путь внутри папки версии Roblox)
    private static List<(string Resource, string Path)> Files(string id)
    {
        var prefix = "mods/" + id + "/";
        return Asm.GetManifestResourceNames()
            .Select(n => (Resource: n, Name: n.Replace('\\', '/')))
            .Where(x => x.Name.StartsWith(prefix, StringComparison.Ordinal))
            .Select(x => (x.Resource, x.Name.Substring(prefix.Length).Replace('/', Path.DirectorySeparatorChar)))
            .SelectMany(file =>
            {
                string platform = Path.Combine("PlatformContent", "pc") + Path.DirectorySeparatorChar;
                if (!file.Item2.StartsWith(platform, StringComparison.OrdinalIgnoreCase))
                    return new[] { file };
                string shared = Path.Combine("content", file.Item2.Substring(platform.Length));
                return new[] { file, (file.Resource, shared) };
            })            .ToList();
    }

    // Моды, которые меняют те же файлы, нельзя включать вместе
    public static bool Conflict(string a, string b) =>
        a != b && Files(a).Select(f => f.Path).Intersect(Files(b).Select(f => f.Path)).Any();

    internal static IEnumerable<string> VersionDirs(LauncherSettings settings) =>
        RobloxService.FindAllOfficialPlayerExecutables(settings.CustomRobloxPath)
            .Select(exe => Path.GetDirectoryName(exe)!);

    /// <summary>Включает мод. Возвращает число заменённых файлов.</summary>
    public static int Enable(string id, LauncherSettings settings)
    {
        int count = 0;
        foreach (var dir in VersionDirs(settings))
        foreach (var (resource, relative) in Files(id))
        {
            var target = Path.Combine(dir, relative);
            if (!File.Exists(target)) continue; // меняем только то, что уже есть в Roblox
            var backup = Path.Combine(BackupRoot, Path.GetFileName(dir), relative);
            if (!File.Exists(backup))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                File.Copy(target, backup);
            }
            using var input = Asm.GetManifestResourceStream(resource)!;
            var pending = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = File.Create(pending)) input.CopyTo(output);
                File.Move(pending, target, true);
            }
            finally
            {
                File.Delete(pending);
            }

            count++;
        }
        return count;
    }

    public static void Disable(string id, LauncherSettings settings)
    {
        foreach (var dir in VersionDirs(settings))
        foreach (var (_, relative) in Files(id))
        {
            var backup = Path.Combine(BackupRoot, Path.GetFileName(dir), relative);
            if (File.Exists(backup)) File.Copy(backup, Path.Combine(dir, relative), true);
        }
    }

    // Нужно после обновления Roblox: новая версия приходит без модов
    // Previous releases could leave these replacements installed after an upgrade.
    private static readonly HashSet<string> RetiredHashes = new()
    {
        "046D2F85375C3758DC3B395F47649364CB5DAC7B763CD6DBF0DA2E0F42C53CB6",
        "09ADCB6E2BE1022983E20C893AEC2FAE1662B36BADC46B05E0BBF5B2638C2D27",
        "0CCFF40FCDC0DB43D2C9E16F6101FCFED86D3C6A910C406B501FD6391690B9FF",
        "0DA6024FEFC9C02AF7AC3CDACA16E667C1086E6D0A8747C8F80D401808C94BC5",
        "0F0CFA39123D18BA5249FD065F90C66730A3EFF683C1AD8E0666834E88A7DF3B",
        "10485D54EC372F339F6FB596E800BC3DC2FA2356FC12B15551BBAADF8D2C462C",
        "14876A90259BA33A093E73B18CE62B2A4C7B06EE997608054DA65414169969C4",
        "1C1D4D378363AB0930B2C8DE9A8756CE6316C4B5C4CE412C53C522BEFC7C42B1",
        "29685FA0252EB7030B2D3DF0A1D57C2E43D5D3F78E762175881DFD9BF980BDBD",
        "29E9969B89F1035279DFCB42353E772C6F0479A366F534E44172C7B3E5EFBF19",
        "32002DEEFA3FA0A0D9C6DCABE839532FE694367AF76545C787FBA08526E5345F",
        "3E271C609AA83FBE7CC6C58F99D778A6276FF4F947770B410F4B4D2CDE409739",
        "40A5543880A97533722890092F72852EAEF626736069FF41FB4A97C4761442B9",
        "416D1389583C7D5FD28EBE21228C4A8DC768B49B8444E212F997832CB9F16BDE",
        "4302AAA8A8A2F1C892DAD723843732D056390D7D749D1AC03EFCF851EDE7F49A",
        "481B085FCC555618D0CC5E3DDE1A9EB4C58C8E883432829926B700589E9C6114",
        "55AEC4F7D4EDAD4C8EED39FDCFE18B695A20B78366EB593D9DFBC54BFA672B13",
        "569348C9A37D3812E32436B3493E66F504F92F029C0C4DB25027C9F2FE525D71",
        "5822ED2F8766B2DEF0BC38413FBF8FAA0D8D94E82512C1F495A8D8F938AB0843",
        "582D74460F90A91E3ABC6D45D22A37EA792D2DBA53DB04A18FB1D764D2A73986",
        "5E7F37D33BB1BDE163EEF7476EC4D6519F355093733B44CCB9E77AA2F49A7976",
        "63D3E7575E8CE1F95FBD066069C1E1506363F2373D69F220E55F523B385D529C",
        "6D5668291F24477A07AFE34F35B5492EEA443D22F95CD118821AB78258587BF9",
        "6E6DE528DF4717AA4F17CE106BB03B6E1183D9499FC004C009C6F4C26ABDB7D9",
        "744E63A35CBB68C0982B90A0B071B607E96E52BD15C1C8B350F4D5E8B65CB111",
        "80CAE4ED07DADC1935BACA90BA0C2FEBF370C87543179238B2D53731C72EC741",
        "84DFA8739B29BFB2DBF6F96DFA181168C0718261DD15FEB5F21EF502E0D5E966",
        "851B145DB6BB996DF8E5FADF535C381AE6FB38DF24D9281A7B77B76FBCD0E20F",
        "8D67F72A7C4988BE565A55F3C818548D68439243B06CA5BC8A148ACE1CB53864",
        "90FF334E09DDA98750360E2FD8B2901DC53A0B5C090AECD3B89A2BDE22C2B6AD",
        "96985B6B7F26FC0D23C1EADC23844E50B544BB90CB27169CD6EAC37DC1F74DD2",
        "A07880265024377696EC9439F2C105D532770914ACBC340B92A192767DD7CCB4",
        "A5C21E8D13067104AB835612E635E23FE3D124E2CB8F1F147FBB09DB27BBCEE9",
        "ACCB3DC7A96CBBE29A2BC7AC54A38F99885B243C3156E0EA6A4B7BACDD09DFDC",
        "B096EEB984EF65E42B5D40AED3DC498AEE487A68D5E9BA3FFFA61C268A8CCFCF",
        "B143B072BF786A620580317BDEEF7BE88E026C8BD741565BF68A5802538B206A",
        "B1F505EFB76E58D6BE7921CF6F81CB36EBDDD14ABA2F1CF09E7779930678CA9B",
        "BEC236C7EB1A9A6F2FBC1FFFEF8E83EF3E47B29B310EB92367FF98D9AC1235B0",
        "C020F8C8301B6A3A84C828FF07AF10A0716BAFBDE64ED57FB0C2F9F5BDBF9BD7",
        "C42F073EC9A4402760BFFC9CFEE86ABB26628CA5590D771386A86FF44A84F0F2",
        "C6252CDECF17E4817E4637B6E8DCC813A8806EF3D242FF1435AFF87E05F3D4E2",
        "C654373F22767BA9D117C249F2E2F0628229B03B8FD96FAB5A0AB06F8172C2B9",
        "CAE2C56611F6E3BD463EC05388E30FE39110942E5CC84D64319D813B01228FA2",
        "D61D4E2625553A6139EB4489B882F28A0B5363ADA98089BB986D3BA17C48F196",
        "E6EC8569665B437355FDDCB22594128F002A5F3A405EE477CEE9BBA7123F308B",
        "F814192C581ACD5AE468D88C781D3B9B959DD96FA4DFA85E46F7CB74F42E9FD0",
        "FDFBFF552D199377489D0D720BCCF0290995408BF2F21DF05577BF352BD4E879",
    };

    public static void RestoreRetiredMods(LauncherSettings settings)
    {
        foreach (var dir in VersionDirs(settings))
        {
            var root = Path.Combine(BackupRoot, Path.GetFileName(dir));
            foreach (var folder in new[] { "PlatformContent/pc/textures", "content/textures" })
            {
                var backups = Path.Combine(root, folder);
                if (!Directory.Exists(backups)) continue;
                foreach (var backup in Directory.EnumerateFiles(backups, "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(dir, Path.GetRelativePath(root, backup));
                    if (!File.Exists(target) || new FileInfo(target).Length > 1048576) continue;
                    using var stream = File.OpenRead(target);
                    var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
                    if (!RetiredHashes.Contains(hash)) continue;
                    stream.Close();
                    var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        File.Copy(backup, temp);
                        File.Move(temp, target, true);
                    }
                    finally { File.Delete(temp); }
                }
            }
        }
    }

    public static void ApplyEnabled(LauncherSettings settings)
    {
        foreach (var id in settings.EnabledBuiltinMods)
        {
            try { Enable(id, settings); }
            catch (Exception) { } // файл занят открытой игрой: применится при следующем запуске
        }
    }
}
