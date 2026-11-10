using System.Diagnostics;

namespace alzheimer_alert_system.Models;

public static class AlertAreas
{
    // shortcut: placeholder until caregivers always set Area; Authority can refine later
    public const string Unspecified = "Unspecified";

    // source: openadmindata.org/api/v1/np/district.json (CC-BY-4.0) name_en
    public static readonly IReadOnlyList<string> Districts =
    [
        "Achham",
        "Arghakhanchi",
        "Baglung",
        "Baitadi",
        "Bajhang",
        "Bajura",
        "Banke",
        "Bara",
        "Bardiya",
        "Bhaktapur",
        "Bhojpur",
        "Chitawan",
        "Dadeldhura",
        "Dailekh",
        "Dang",
        "Darchula",
        "Dhading",
        "Dhankuta",
        "Dhanusa",
        "Dolakha",
        "Dolpa",
        "Doti",
        "Gorkha",
        "Gulmi",
        "Humla",
        "Ilam",
        "Jajarkot",
        "Jhapa",
        "Jumla",
        "Kailali",
        "Kalikot",
        "Kanchanpur",
        "Kapilbastu",
        "Kaski",
        "Kathmandu",
        "Kavrepalanchok",
        "Khotang",
        "Lalitpur",
        "Lamjung",
        "Mahottari",
        "Makwanpur",
        "Manang",
        "Morang",
        "Mugu",
        "Mustang",
        "Myagdi",
        "Nawalparasi East",
        "Nawalparasi West",
        "Nuwakot",
        "Okhaldhunga",
        "Palpa",
        "Panchthar",
        "Parbat",
        "Parsa",
        "Pyuthan",
        "Ramechhap",
        "Rasuwa",
        "Rautahat",
        "Rolpa",
        "Rukum East",
        "Rukum West",
        "Rupandehi",
        "Salyan",
        "Sankhuwasabha",
        "Saptari",
        "Sarlahi",
        "Sindhuli",
        "Sindhupalchok",
        "Siraha",
        "Solukhumbu",
        "Sunsari",
        "Surkhet",
        "Syangja",
        "Tanahu",
        "Taplejung",
        "Terhathum",
        "Udayapur"
    ];

    private static readonly Dictionary<string, string> CanonicalByKey =
        Districts.ToDictionary(d => d, d => d, StringComparer.OrdinalIgnoreCase);

    static AlertAreas()
    {
        Debug.Assert(Districts.Count == 77);
        Debug.Assert(Districts.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 77);
    }

    public static bool TryResolve(string? input, out string district)
    {
        district = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        return CanonicalByKey.TryGetValue(input.Trim(), out district!);
    }

    public static bool IsDistrict(string? input) => TryResolve(input, out _);
}
