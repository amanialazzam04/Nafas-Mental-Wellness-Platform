"use strict";
(function () {
  document.addEventListener("DOMContentLoaded", function () {
    const dialog = document.getElementById("support-history-dialog");
    document.getElementById("support-view-all")?.addEventListener("click", function () {
      if (dialog?.showModal) dialog.showModal();
      else dialog?.setAttribute("open", "");
    });
    document.getElementById("support-history-close")?.addEventListener("click", function () {
      dialog?.close();
    });
  });
})();
