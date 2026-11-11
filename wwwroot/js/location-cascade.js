(function () {
  var cache = null;

  function loadTree() {
    if (cache) {
      return Promise.resolve(cache);
    }
    return fetch('/data/nepal-hierarchy.json')
      .then(function (r) { return r.json(); })
      .then(function (doc) {
        var tree = {};
        (doc.data || []).forEach(function (p) {
          var province = p.name && p.name.en;
          if (!province) return;
          tree[province] = {};
          (p.district || []).forEach(function (d) {
            var district = d.name && d.name.en;
            if (!district) return;
            tree[province][district] = (d.local_unit || [])
              .map(function (u) { return u.name && u.name.en; })
              .filter(Boolean)
              .sort(function (a, b) { return a.localeCompare(b); });
          });
        });
        cache = tree;
        return cache;
      });
  }

  function fillSelect(select, items, selected, placeholder) {
    if (!select) return;
    var keep = selected || select.value || '';
    select.innerHTML = '';
    var empty = document.createElement('option');
    empty.value = '';
    empty.textContent = placeholder;
    select.appendChild(empty);
    items.forEach(function (item) {
      var opt = document.createElement('option');
      opt.value = item;
      opt.textContent = item;
      if (item === keep) opt.selected = true;
      select.appendChild(opt);
    });
  }

  function bindRoot(root) {
    var province = root.querySelector('[data-location-province]');
    var district = root.querySelector('[data-location-district]');
    var municipality = root.querySelector('[data-location-municipality]');
    if (!province || !district) return;

    loadTree().then(function (tree) {
      var provinces = Object.keys(tree).sort(function (a, b) { return a.localeCompare(b); });
      var selectedProvince = province.value || province.getAttribute('data-selected') || '';
      var selectedDistrict = district.value || district.getAttribute('data-selected') || '';
      var selectedMunicipality = municipality
        ? (municipality.value || municipality.getAttribute('data-selected') || '')
        : '';

      if (!selectedProvince && selectedDistrict) {
        provinces.some(function (p) {
          if (tree[p][selectedDistrict]) {
            selectedProvince = p;
            return true;
          }
          return false;
        });
      }

      var provinceEmpty = province.getAttribute('data-empty-label') || 'Select province';
      var districtEmpty = district.getAttribute('data-empty-label') || 'Select district';
      var municipalityEmpty = municipality
        ? (municipality.getAttribute('data-empty-label') || 'Select municipality')
        : 'Select municipality';

      fillSelect(province, provinces, selectedProvince, provinceEmpty);

      function allDistricts() {
        var set = {};
        Object.keys(tree).forEach(function (p) {
          Object.keys(tree[p]).forEach(function (d) { set[d] = true; });
        });
        return Object.keys(set).sort(function (a, b) { return a.localeCompare(b); });
      }

      function refreshDistricts() {
        var list = province.value
          ? Object.keys(tree[province.value] || {}).sort(function (a, b) { return a.localeCompare(b); })
          : (district.getAttribute('data-empty-label') ? allDistricts() : []);
        fillSelect(district, list, selectedDistrict, districtEmpty);
        selectedDistrict = '';
        refreshMunicipalities();
      }

      function refreshMunicipalities() {
        if (!municipality) return;
        var list = (tree[province.value] && tree[province.value][district.value]) || [];
        fillSelect(municipality, list, selectedMunicipality, municipalityEmpty);
        selectedMunicipality = '';
      }

      province.addEventListener('change', function () {
        selectedDistrict = '';
        selectedMunicipality = '';
        refreshDistricts();
      });
      district.addEventListener('change', function () {
        selectedMunicipality = '';
        refreshMunicipalities();
      });
      refreshDistricts();
    });
  }

  document.querySelectorAll('[data-location-cascade]').forEach(bindRoot);
})();
