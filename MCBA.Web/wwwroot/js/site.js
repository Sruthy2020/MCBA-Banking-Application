    (function(){
      const group = document.querySelector('.filter-toggle');
      if(!group) return;

      group.addEventListener('click', (e) => {
        const btn = e.target.closest('button[data-filter]');
        if(!btn) return;

        [...group.querySelectorAll('button')].forEach(b => b.classList.remove('active'));
        btn.classList.add('active');

        const mode = btn.getAttribute('data-filter');
        const rows = document.querySelectorAll('#txnBody .txn-row');

        rows.forEach(r => {
          const flow = r.getAttribute('data-flow'); 
          let show = true;
          if (mode === 'credits') show = (flow === 'credit');
          if (mode === 'debits')  show = (flow === 'debit');
          r.style.display = show ? '' : 'none';
        });
      });
    })();


(function () {
  function byId(id) { return document.getElementById(id); }

  function initChangePasswordPage() {
    const currentPw = byId("CurrentPassword");
    const newPw     = byId("NewPassword");
    const confirmPw = byId("ConfirmNewPassword");
    if (!currentPw || !newPw || !confirmPw) return;

    document.querySelectorAll("[data-toggle-password]").forEach(btn => {
      btn.addEventListener("click", () => {
        const fieldId = btn.getAttribute("data-toggle-password");
        const input = byId(fieldId);
        const icon  = btn.querySelector(".bi");
        if (!input || !icon) return;
        const showing = input.type === "text";
        input.type = showing ? "password" : "text";
        icon.classList.toggle("bi-eye", showing);
        icon.classList.toggle("bi-eye-slash", !showing);
      });
    });

    const capsTargets = ["CurrentPassword", "NewPassword", "ConfirmNewPassword"];
    function handleCaps(evt) {
      const id   = evt.target && evt.target.id;
      const warn = document.querySelector(`[data-caps='${id}']`);
      if (!warn) return;
      if (evt.getModifierState && evt.getModifierState("CapsLock")) {
        warn.style.display = "block";
      } else {
        warn.style.display = "none";
      }
    }
    capsTargets.forEach(id => {
      const input = byId(id);
      if (!input) return;
      input.addEventListener("keydown", handleCaps);
      input.addEventListener("keyup", handleCaps);
      input.addEventListener("blur", () => {
        const warn = document.querySelector(`[data-caps='${id}']`);
        if (warn) warn.style.display = "none";
      });
    });

    const bar   = byId("pwStrengthBar");
    const label = byId("pwStrengthLabel");
    const reqEls = document.querySelectorAll(".requirement");

    function updateStrength() {
      const v = newPw.value || "";
      const checks = {
        len:    v.length >= 8,
        letter: /[A-Za-z]/.test(v),
        digit:  /\d/.test(v),
        upper:  /[A-Z]/.test(v),
        symbol: /[^A-Za-z0-9]/.test(v)
      };

      reqEls.forEach(el => {
        const key  = el.getAttribute("data-req");
        const met  = !!checks[key];
        el.classList.toggle("met", met);
        const icon = el.querySelector(".bi");
        if (icon) icon.className = met ? "bi bi-check-circle-fill" : "bi bi-dot";
      });

      if (bar && label) {
        let score = 0;
        Object.values(checks).forEach(ok => { if (ok) score += 20; });
        bar.style.width = score + "%";
        bar.classList.remove("bg-danger", "bg-warning", "bg-success");
        if (!v) {
          bar.style.width = "0%";
          label.textContent = "—";
        } else if (score <= 40) {
          bar.classList.add("bg-danger");  label.textContent = "Weak";
        } else if (score <= 80) {
          bar.classList.add("bg-warning"); label.textContent = "Okay";
        } else {
          bar.classList.add("bg-success"); label.textContent = "Strong";
        }
      }

      updateMatch();
    }

    const matchHelp = byId("matchHelp");
    function updateMatch() {
      const v1 = newPw.value || "";
      const v2 = confirmPw.value || "";
      if (!matchHelp) return;
      if (!v1 && !v2) { matchHelp.textContent = ""; return; }
      if (v1 === v2) {
        matchHelp.innerHTML = "<span class='text-success'><i class='bi bi-check2-circle me-1'></i>Passwords match</span>";
      } else {
        matchHelp.innerHTML = "<span class='text-danger'><i class='bi bi-x-circle me-1'></i>Passwords do not match</span>";
      }
    }

    newPw.addEventListener("input", updateStrength);
    confirmPw.addEventListener("input", updateMatch);
    updateStrength();
    updateMatch();
  }

  document.addEventListener("DOMContentLoaded", initChangePasswordPage);
})();
