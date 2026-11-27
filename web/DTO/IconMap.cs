namespace JohnChef.DTO;

/// <summary>Ánh xạ emoji món ăn &amp; loại món → icon SVG (dùng cho trang công khai và quản lý).</summary>
public static class IconMap
{
    public const string CatOptions =
        "salad|Khai vị;steak|Món chính;pizza|Pizza;pasta|Mì Ý;burger|Burger;bowl|Phở / Bún;soup|Súp;pot|Món hầm / Lẩu;" +
        "rice|Cơm;bread|Bánh mì;crab|Hải sản / Cua;shrimp|Tôm;fish|Cá;squid|Mực;shell|Ốc / Hàu;" +
        "meat|Thịt nướng;drumstick|Gà;sausage|Xúc xích;duck|Vịt;skewer|Xiên nướng;fries|Món phụ;leaf|Rau xanh;" +
        "mountain|Tây Bắc;bamboo|Món tre;pancake|Bánh crepe;cake|Tráng miệng;flan|Bánh flan;icecream|Kem;chocolate|Sô-cô-la;" +
        "cocktail|Đồ uống;wine|Rượu vang;wineset|Tiệc rượu;coffee|Cà phê;tea|Trà;juice|Nước ép;smoothie|Sinh tố;" +
        "beer|Bia;cola|Nước ngọt;water|Nước suối;star|Món đặc biệt;chef|Đầu bếp;basket|Tươi sạch;plate|Đĩa mặc định";

    static readonly HashSet<string> ValidIcons = CatOptions.Split(';')
        .Select(x => x.Split('|')[0])
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    static readonly Dictionary<string, (string Icon, string Tint)> Food = new()
    {
        ["🥗"] = ("salad", "green"), ["🍤"] = ("shrimp", "sea"), ["🍲"] = ("soup", "warm"), ["🥖"] = ("bread", "warm"), ["🍜"] = ("bowl", "warm"), ["🍚"] = ("rice", "warm"), ["🥩"] = ("steak", "meat"),
        ["🐟"] = ("fish", "sea"), ["🍝"] = ("pasta", "warm"), ["🍕"] = ("pizza", "gold"), ["🍔"] = ("burger", "gold"), ["🍣"] = ("fish", "sea"), ["🍖"] = ("meat", "meat"), ["🦞"] = ("crab", "sea"),
        ["🦪"] = ("shell", "sea"), ["🦑"] = ("squid", "sea"), ["🐚"] = ("shell", "sea"), ["🦀"] = ("crab", "sea"), ["🍟"] = ("fries", "gold"), ["🥬"] = ("leaf", "green"), ["🍰"] = ("cake", "sweet"),
        ["🍮"] = ("flan", "sweet"), ["🍧"] = ("icecream", "sweet"), ["☕"] = ("coffee", "drink"), ["🍹"] = ("tea", "drink"), ["🍊"] = ("juice", "drink"), ["🥑"] = ("smoothie", "drink"), ["🍷"] = ("wine", "drink"),
        ["🍺"] = ("beer", "drink"), ["🥤"] = ("cola", "drink"), ["💧"] = ("water", "drink"), ["🍸"] = ("cocktail", "drink"), ["🌭"] = ("sausage", "meat"), ["🍗"] = ("drumstick", "meat"), ["🥘"] = ("pot", "warm"),
        ["🎋"] = ("bamboo", "green"), ["🌿"] = ("leaf", "green"), ["🎍"] = ("bamboo", "green"), ["🥞"] = ("pancake", "warm"), ["🍢"] = ("skewer", "meat"), ["🦆"] = ("duck", "gold"), ["🍫"] = ("chocolate", "sweet"),
        ["⭐"] = ("star", "gold"), ["🏔"] = ("mountain", "green"), ["🍽"] = ("plate", "warm"), ["🍴"] = ("plate", "warm"),
    };

    public static (string Icon, string Tint) Of(string? h) => Food.TryGetValue((h ?? "").Replace("\uFE0F", "").Trim(), out var v) ? v : ("plate", "warm");

    public static string Cat(string? name, string? icon = null)
    {
        var ic = (icon ?? "").Trim().ToLowerInvariant();
        if (ic.Length > 0 && ValidIcons.Contains(ic)) return ic;
        var l = (name ?? "").ToLowerInvariant();
        return l.Contains("khai") ? "salad" : l.Contains("hải") ? "crab" : l.Contains("phụ") ? "fries" : l.Contains("tráng") ? "cake" : l.Contains("uống") ? "cocktail" : l.Contains("đặc") ? "star" : l.Contains("tây bắc") ? "mountain" : "steak";
    }
}
