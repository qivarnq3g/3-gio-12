// Đốm sáng trên các bề mặt kính đi theo con trỏ. Không có tệp này thì trang vẫn đủ chức năng.
(function () {
  if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;

  document.querySelectorAll(".glass").forEach(function (el) {
    el.addEventListener("pointermove", function (event) {
      var box = el.getBoundingClientRect();
      el.style.setProperty("--mx", event.clientX - box.left + "px");
      el.style.setProperty("--my", event.clientY - box.top + "px");
    });
    el.addEventListener("pointerleave", function () {
      el.style.removeProperty("--mx");
      el.style.removeProperty("--my");
    });
  });
})();
