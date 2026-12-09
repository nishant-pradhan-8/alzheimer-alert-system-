document.querySelectorAll(".flash-stack .toast").forEach(function (el) {
  bootstrap.Toast.getOrCreateInstance(el).show();
});
