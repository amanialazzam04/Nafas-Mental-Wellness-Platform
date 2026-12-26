
document.addEventListener("DOMContentLoaded", function () {

  // =========================
  // 1. GET HTML ELEMENTS
  // =========================

  const moodButtons = document.querySelectorAll(".mood-option");
  const saveMoodButton = document.getElementById("save-mood");
  const moodFeedback = document.getElementById("mood-feedback");
  const lowMoodAlert = document.getElementById("low-mood-alert");
  const moodNote = document.getElementById("mood-note");

  const taskCheckboxes = document.querySelectorAll(
    ".daily-task input[type='checkbox']"
  );

  const progressText = document.getElementById("task-progress-text");
  const progressFill = document.getElementById("task-progress-fill");
  const progressBar = document.getElementById("task-progress-bar");

  const breathingButton = document.getElementById("breathing-button");
  const breathingCircle = document.getElementById("breathing-circle");
  const breathingText = document.getElementById("breathing-text");

  const toast = document.getElementById("wellness-toast");
  const personalState = window.NafasPersonalState;

  // =========================
  // 2. VARIABLES
  // =========================

  let selectedMood = "";
  let lowMoodCount = 0;
  let toastTimer;
  let breathingTimer;
  let breathingRunning = false;

  const moodMessages = {
    great: "Glad you're feeling good today. Keep doing what supports you!",
    okay: "It's okay to have an ordinary day. Take it one step at a time.",
    low: "Thank you for checking in. Be gentle with yourself today.",
    anxious: "Take a slow breath. You don't need to solve everything at once."
  };

  // =========================
  // 3. SHOW MESSAGE
  // =========================

  function showToast(message) {
    if (!toast) return;

    toast.textContent = message;
    toast.classList.add("show");

    clearTimeout(toastTimer);

    toastTimer = setTimeout(function () {
      toast.classList.remove("show");
    }, 3000);
  }

  // =========================
  // 4. SELECT MOOD
  // =========================

  moodButtons.forEach(function (button) {

    button.addEventListener("click", function () {

      selectedMood = button.dataset.mood;

      moodButtons.forEach(function (item) {
        const isSelected = item === button;

        item.classList.toggle("selected", isSelected);
        item.setAttribute("aria-pressed", String(isSelected));
      });

      if (moodFeedback) {
        moodFeedback.style.color = "";
        moodFeedback.textContent =
          "Mood selected. Press Save mood to confirm your check-in.";
      }

    });

  });

  // =========================
  // 5. SAVE MOOD
  // =========================

  if (saveMoodButton) {

    saveMoodButton.addEventListener("click", function () {

      // Make sure the user selected a mood.
      if (!selectedMood) {

        if (moodFeedback) {
          moodFeedback.style.color = "#a33c3c";
          moodFeedback.textContent =
            "Please choose a mood before saving.";
        }

        return;
      }

      // Display a message for the selected mood.
      if (moodFeedback) {
        moodFeedback.style.color = "#27856c";
        moodFeedback.textContent = moodMessages[selectedMood];
      }

      // Count confirmed Low mood check-ins.
      if (selectedMood === "low") {

        lowMoodCount++;

        // Show alert on the sixth Low mood check-in.
        if (lowMoodCount > 5 && lowMoodAlert) {
          lowMoodAlert.hidden = false;
        }

      }

      if (personalState?.userId()) {
        const moodName = selectedMood.charAt(0).toUpperCase() + selectedMood.slice(1);
        const entry = { mood: moodName, timestamp: new Date().toISOString(), userEmail: personalState.userId() };
        personalState.update("moodHistory", [], function (history) {
          return [entry, ...(Array.isArray(history) ? history : [])].slice(0, 500);
        });
        try {
          const legacyKey = "nafas.personalMoodCheckins.demo.v1";
          const legacy = JSON.parse(localStorage.getItem(legacyKey) || "[]");
          const entries = Array.isArray(legacy) ? legacy : [];
          entries.unshift(entry);
          localStorage.setItem(legacyKey, JSON.stringify(entries.slice(0, 1000)));
        } catch (_) {}
        try { window.NafasSharing?.saveMood(moodName); } catch (_) {}
      }

      // Clear the note after the check-in.
      // No browser storage is used.
      if (moodNote) {
        moodNote.value = "";
      }

      showToast("Your mood check-in is complete.");

    });

  }

  // =========================
  // 6. DAILY TASKS
  // =========================

  function updateTaskProgress() {

    const activityIds = Array.from(taskCheckboxes).map(checkbox => checkbox.dataset.activityId).filter(Boolean);
    const activities = {};
    Array.from(taskCheckboxes).forEach(checkbox => { activities[checkbox.dataset.activityId] = checkbox.checked; });
    let saved = false;
    if (personalState?.userId()) {
      const day = personalState.localDay();
      const days = personalState.read("wellnessDays", {});
      const record = days && typeof days === "object" && !Array.isArray(days) && days[day] ? days[day] : { activities: {} };
      record.activities = { ...(record.activities || {}), ...activities };
      record.updatedAt = new Date().toISOString();
      const dailyProgress = personalState.progressFor(record, activityIds);
      const completed = dailyProgress.completed;
      const total = dailyProgress.total;
      const percentage = dailyProgress.percentage;
      const next = { ...(days && typeof days === "object" && !Array.isArray(days) ? days : {}), [day]: record };
      saved = personalState.write("wellnessDays", next);
      try { if (window.NafasSharing?.saveActivities) window.NafasSharing.saveActivities(); } catch (_) {}
      window.dispatchEvent(new CustomEvent("nafas:wellnesschange", { detail: personalState.progressFor(record, activityIds) }));
      if (progressText) progressText.textContent = completed + " of " + total + " completed";
      if (progressFill) progressFill.style.width = percentage + "%";
      if (progressBar) {
        progressBar.setAttribute("aria-valuenow", String(percentage));
        progressBar.setAttribute("aria-valuetext", completed + " of " + total + " completed");
      }
    } else {
      const total = taskCheckboxes.length;
      const completed = Array.from(taskCheckboxes).filter(checkbox => checkbox.checked).length;
      const percentage = total ? Math.round(completed / total * 100) : 0;
      if (progressText) progressText.textContent = completed + " of " + total + " completed";
      if (progressFill) progressFill.style.width = percentage + "%";
      if (progressBar) progressBar.setAttribute("aria-valuenow", String(percentage));
    }
    const savedLabel = document.getElementById("daily-progress-saved");
    if (savedLabel) savedLabel.textContent = saved ? "Today's progress is saved for this account." : "Progress is available for this visit only.";

    // Update completed task appearance.
    taskCheckboxes.forEach(function (checkbox) {

      const task = checkbox.closest(".daily-task");

      if (task) {
        task.classList.toggle("completed", checkbox.checked);
      }

    });

  }

  const currentDay = personalState?.localDay();
  const storedDays = personalState?.read("wellnessDays", {});
  const todayRecord = storedDays && currentDay ? storedDays[currentDay] : null;
  taskCheckboxes.forEach(function (checkbox) {
    checkbox.checked = Boolean(todayRecord?.activities?.[checkbox.dataset.activityId]);
    checkbox.addEventListener("change", updateTaskProgress);
  });

  // Display initial progress.
  updateTaskProgress();

  // =========================
  // 7. BREATHING EXERCISE
  // =========================

  function setBreathingPhase(phase, label, duration) {

    if (!breathingCircle || !breathingText) return;

    breathingCircle.classList.remove(
      "inhale",
      "hold",
      "exhale"
    );

    breathingCircle.classList.add(phase);
    breathingCircle.textContent = label;
    breathingText.textContent = label;

    clearTimeout(breathingTimer);

    if (duration) {
      breathingTimer = setTimeout(
        runNextBreathingPhase,
        duration
      );
    }

  }

  function runNextBreathingPhase() {

    if (!breathingRunning) return;

    const phase = breathingCircle.dataset.phase;

    if (phase === "inhale") {

      breathingCircle.dataset.phase = "hold";

      setBreathingPhase("hold", "Hold", 2000);

    } else if (phase === "hold") {

      breathingCircle.dataset.phase = "exhale";

      setBreathingPhase("exhale", "Breathe out", 6000);

    } else {

      breathingCircle.dataset.phase = "inhale";

      setBreathingPhase("inhale", "Breathe in", 4000);

    }

  }

  function stopBreathing() {

    breathingRunning = false;

    clearTimeout(breathingTimer);

    if (breathingCircle) {

      breathingCircle.classList.remove(
        "inhale",
        "hold",
        "exhale"
      );

      breathingCircle.textContent = "Breathe";
      breathingCircle.dataset.phase = "inhale";

    }

    if (breathingText) {
      breathingText.textContent =
        "Breathe gently at your own pace. Stop whenever you need to.";
    }

    if (breathingButton) {
      breathingButton.textContent = "Start breathing";
    }

  }

  if (breathingButton && breathingCircle && breathingText) {

    breathingCircle.dataset.phase = "inhale";

    breathingButton.addEventListener("click", function () {

      // Stop the exercise if it is already running.
      if (breathingRunning) {
        stopBreathing();
        return;
      }

      // Start the exercise.
      breathingRunning = true;

      breathingButton.textContent = "Stop exercise";
      breathingCircle.dataset.phase = "inhale";

      setBreathingPhase(
        "inhale",
        "Breathe in",
        4000
      );

    });

  }

});
