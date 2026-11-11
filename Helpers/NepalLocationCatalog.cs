using System.Diagnostics;
using System.Text.Json;

namespace alzheimer_alert_system.Helpers;

/// <summary>
/// Bundled Nepal admin divisions (Province → District → Municipality).
/// Source: open-admin-data/nepal-administrative-divisions hierarchy.json (CC-BY-4.0).
/// </summary>
public static class NepalLocationCatalog
{
    private static readonly object Gate = new();
    private static Dictionary<string, Dictionary<string, List<string>>>? _tree;
    private static Dictionary<string, string>? _districtCanonical;
    private static List<string>? _provinces;
    private static List<string>? _districts;

    public static IReadOnlyList<string> Provinces
    {
        get
        {
            EnsureLoaded();
            return _provinces!;
        }
    }

    public static IReadOnlyList<string> Districts
    {
        get
        {
            EnsureLoaded();
            return _districts!;
        }
    }

    public static void Load(string jsonPath)
    {
        lock (Gate)
        {
            if (_tree is not null)
            {
                return;
            }

            using var stream = File.OpenRead(jsonPath);
            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement.GetProperty("data");

            var tree = new Dictionary<string, Dictionary<string, List<string>>>(StringComparer.OrdinalIgnoreCase);
            var districtCanonical = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var provinces = new List<string>();

            foreach (var provinceEl in root.EnumerateArray())
            {
                var province = provinceEl.GetProperty("name").GetProperty("en").GetString()?.Trim();
                if (string.IsNullOrEmpty(province))
                {
                    continue;
                }

                provinces.Add(province);
                var districts = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

                if (provinceEl.TryGetProperty("district", out var districtArr))
                {
                    foreach (var districtEl in districtArr.EnumerateArray())
                    {
                        var district = districtEl.GetProperty("name").GetProperty("en").GetString()?.Trim();
                        if (string.IsNullOrEmpty(district))
                        {
                            continue;
                        }

                        districtCanonical[district] = district;
                        var municipalities = new List<string>();
                        if (districtEl.TryGetProperty("local_unit", out var unitArr))
                        {
                            foreach (var unitEl in unitArr.EnumerateArray())
                            {
                                var unit = unitEl.GetProperty("name").GetProperty("en").GetString()?.Trim();
                                if (!string.IsNullOrEmpty(unit))
                                {
                                    municipalities.Add(unit);
                                }
                            }
                        }

                        municipalities.Sort(StringComparer.OrdinalIgnoreCase);
                        districts[district] = municipalities;
                    }
                }

                tree[province] = districts;
            }

            provinces.Sort(StringComparer.OrdinalIgnoreCase);
            var allDistricts = districtCanonical.Values.OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();

            _tree = tree;
            _districtCanonical = districtCanonical;
            _provinces = provinces;
            _districts = allDistricts;

            Debug.Assert(_provinces.Count == 7);
            Debug.Assert(_districts.Count == 77);
            Debug.Assert(IsValidPath("Bagmati", "Kathmandu", "Kathmandu"));
            Debug.Assert(!IsValidPath("Bagmati", "Kathmandu", "NotARealMunicipality"));
        }
    }

    public static IReadOnlyList<string> GetDistricts(string? province)
    {
        EnsureLoaded();
        if (string.IsNullOrWhiteSpace(province) || !_tree!.TryGetValue(province.Trim(), out var districts))
        {
            return [];
        }

        return districts.Keys.OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static IReadOnlyList<string> GetMunicipalities(string? province, string? district)
    {
        EnsureLoaded();
        if (string.IsNullOrWhiteSpace(province)
            || string.IsNullOrWhiteSpace(district)
            || !_tree!.TryGetValue(province.Trim(), out var districts)
            || !districts.TryGetValue(district.Trim(), out var municipalities))
        {
            return [];
        }

        return municipalities;
    }

    public static bool TryResolveDistrict(string? input, out string district)
    {
        EnsureLoaded();
        district = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        return _districtCanonical!.TryGetValue(input.Trim(), out district!);
    }

    public static bool IsValidPath(string? province, string? district, string? municipality)
    {
        EnsureLoaded();
        if (string.IsNullOrWhiteSpace(province)
            || string.IsNullOrWhiteSpace(district)
            || string.IsNullOrWhiteSpace(municipality))
        {
            return false;
        }

        if (!_tree!.TryGetValue(province.Trim(), out var districts)
            || !districts.TryGetValue(district.Trim(), out var municipalities))
        {
            return false;
        }

        return municipalities.Contains(municipality.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public static bool TryCanonicalPath(
        string? province,
        string? district,
        string? municipality,
        out string canonicalProvince,
        out string canonicalDistrict,
        out string canonicalMunicipality)
    {
        canonicalProvince = string.Empty;
        canonicalDistrict = string.Empty;
        canonicalMunicipality = string.Empty;
        EnsureLoaded();

        if (string.IsNullOrWhiteSpace(province)
            || string.IsNullOrWhiteSpace(district)
            || string.IsNullOrWhiteSpace(municipality)
            || !_tree!.TryGetValue(province.Trim(), out var districts))
        {
            return false;
        }

        canonicalProvince = _provinces!.First(p => p.Equals(province.Trim(), StringComparison.OrdinalIgnoreCase));

        var districtKey = district.Trim();
        if (!districts.TryGetValue(districtKey, out var municipalities)
            || !_districtCanonical!.TryGetValue(districtKey, out canonicalDistrict!))
        {
            return false;
        }

        var municipalityKey = municipality.Trim();
        var match = municipalities.FirstOrDefault(m => m.Equals(municipalityKey, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            return false;
        }

        canonicalMunicipality = match;
        return true;
    }

    public static string Format(string province, string district, string municipality, string? detail = null)
    {
        var place = $"{municipality}, {district}, {province}";
        return string.IsNullOrWhiteSpace(detail) ? place : $"{place} — {detail.Trim()}";
    }

    public static string FormatCase(Models.MissingCase missingCase) =>
        Format(
            missingCase.LastSeenProvince,
            missingCase.LastSeenDistrict,
            missingCase.LastSeenMunicipality,
            missingCase.LastSeenLocation);

    private static void EnsureLoaded()
    {
        if (_tree is not null)
        {
            return;
        }

        throw new InvalidOperationException("NepalLocationCatalog.Load must be called at startup.");
    }
}
