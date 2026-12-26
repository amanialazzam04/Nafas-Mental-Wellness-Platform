document.addEventListener("DOMContentLoaded", function () {
  document.querySelectorAll(".logout-link").forEach(function (link) {
    link.addEventListener("click", function () {
      try { sessionStorage.removeItem("nafas.activeDemoAccount.v1"); } catch (error) {}
    });
  });
  const bookingForm = document.getElementById("booking-form");
  const therapistSelect = document.getElementById("therapist-select");
  const sessionDate = document.getElementById("session-date");
  const sessionTime = document.getElementById("session-time");
  const sessionType = document.getElementById("session-type");
  const bookingKind = document.getElementById("booking-kind");
  const sessionNote = document.getElementById("session-note");

  const bookingMessage = document.getElementById("booking-message");
  const requestList = document.getElementById("request-list");
  const noteCount = document.getElementById("note-count");

  const groupMessage = document.getElementById("group-message");
  const reflectionEntry = document.getElementById("venting-entry");
  const reflectionCount = document.getElementById("reflection-count");
  const reflectionMessage = document.getElementById("reflection-message");
  const reflectionSafetyMessage = document.getElementById("reflection-safety-message");
  const profileDialog = document.getElementById("therapist-profile-dialog");
  const t = value => window.NafasPersonalI18n?.t(value) || value;

  const tabIds = ["find-tab", "chats-tab", "sessions-tab", "support-tab"];
  function openTab(tabId) {
    if (!tabIds.includes(tabId)) return;
    document.getElementById("sessions-hub").hidden = true;
    document.getElementById("upcoming-sessions").hidden = true;
    document.querySelector(".service-back").hidden = false;
    tabIds.forEach(id => {
      const panel = document.getElementById(id);
      const button = document.querySelector(`[data-session-tab="${id}"]`);
      const active = id === tabId;
      if (panel) panel.hidden = !active;
      button?.setAttribute("aria-selected", String(active));
      if (button) button.tabIndex = active ? 0 : -1;
    });
    if (tabId === "chats-tab") renderAcceptedChats();
    document.getElementById(tabId)?.scrollIntoView({ block: "start", behavior: "smooth" });
  }
  document.querySelectorAll("[data-session-tab]").forEach(button => button.addEventListener("click", () => openTab(button.dataset.sessionTab)));
  document.querySelectorAll("[data-session-tab]").forEach(button => button.addEventListener("keydown", event => {
    if (!["ArrowLeft", "ArrowRight"].includes(event.key)) return;
    event.preventDefault();
    const buttons = [...document.querySelectorAll("[data-session-tab]")];
    const direction = event.key === "ArrowRight" ? 1 : -1;
    const next = buttons[(buttons.indexOf(button) + direction + buttons.length) % buttons.length];
    openTab(next.dataset.sessionTab); next.focus();
  }));
  document.querySelectorAll("[data-open-tab]").forEach(link => link.addEventListener("click", event => {
    event.preventDefault();
    if (link.hasAttribute("data-open-video-session") && assignedTherapistName) prepareBooking(assignedTherapistName, "video");
    else openTab(link.dataset.openTab);
  }));
  const requestedTab = new URLSearchParams(location.search).get("tab");
  if (requestedTab === "sessions-tab") openTab(requestedTab);
  document.querySelector("[data-open-hub]")?.addEventListener("click", () => {
    tabIds.forEach(id => { const panel = document.getElementById(id); if (panel) panel.hidden = true; });
    document.getElementById("sessions-hub").hidden = false;
    document.getElementById("upcoming-sessions").hidden = false;
    document.querySelector(".service-back").hidden = true;
    document.querySelector(".page-header").scrollIntoView({ behavior: "smooth", block: "start" });
  });
  document.getElementById("open-private-reflection")?.addEventListener("click", () => {
    const panel = document.getElementById("personal-reflection"); panel.hidden = false; document.getElementById("reflection-title").focus(); panel.scrollIntoView({ behavior: "smooth", block: "start" });
  });

  let activeDemoAccount = null;
  try { activeDemoAccount = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
  const personalState = window.NafasPersonalState;
  const assignedInfo = null;
  const assignedTherapistName = assignedInfo?.status === "accepted" ? String(assignedInfo.name || "") : "";
  const bookingSharedKey = "nafas.therapistBookings.v1";
  function syncTherapistTransactions(rows) {
    if (!Array.isArray(rows) || activeDemoAccount?.role !== "user") return;
    let transactions = []; try { transactions = JSON.parse(localStorage.getItem("nafas.therapistTransactions.v1") || "[]"); } catch (_) {}
    if (!Array.isArray(transactions)) transactions = [];
    const email = String(activeDemoAccount.email || "").trim().toLowerCase(), config = (() => { try { return JSON.parse(localStorage.getItem("nafas.therapistCommissionConfig.v1") || "null"); } catch (_) { return null; } })();
    let changed = false;
    rows.forEach(request => {
      if (!request?.paidAt || !request.therapistEmail) return;
      const id = `booking-${email}:${request.id}`, index = transactions.findIndex(row => row.id === id);
      const amount = Number.parseFloat(String(request.therapistSnapshot?.price ?? request.samplePrice ?? "").replace(/[^0-9.]/g, ""));
      if (!Number.isFinite(amount) || amount <= 0) return;
      const prior = index >= 0 ? transactions[index] : null;
      const refundPercent = Number(request.refundPercentage ?? request.refundPercent);
      const exceptional = request.problemReport === "exceptional" || request.refundStatus === "admin-review";
      const next = { ...(prior || {}), id, bookingId: `${email}:${request.id}`, therapistEmail: String(request.therapistEmail || "").toLowerCase(), personalEmail: email, amountJod: prior?.amountJod ?? amount, commissionPercent: prior?.commissionPercent ?? (Number.isFinite(Number(config?.percent)) ? Number(config.percent) : null), commissionSnapshotConfigured: prior?.commissionSnapshotConfigured ?? (Number.isFinite(Number(config?.percent)) && Number(config.percent) >= 0 && Number(config.percent) <= 100), status: exceptional ? "refund-exception-review" : Number.isFinite(refundPercent) && refundPercent > 0 ? "refund-requested" : ["completed","no-show"].includes(request.status) || request.status === "cancelled" && request.paidAt ? "completed" : prior?.status || "pending", refundPercent: Number.isFinite(refundPercent) ? refundPercent : prior?.refundPercent ?? null, refundReason: request.problemReport || prior?.refundReason, paidAt: request.paidAt, completedAt: request.completedAt || (["no-show","cancelled"].includes(request.status) ? request.updatedAt || request.cancelledAt : prior?.completedAt), demo: true };
      if (prior) transactions[index] = next; else transactions.push(next);
      changed = true;
    });
    if (changed) { try { localStorage.setItem("nafas.therapistTransactions.v1", JSON.stringify(transactions)); } catch (_) {} }
  }
  const persistRequests = () => {
    const saved = Boolean(personalState?.write("individualBookings", requests));
    try {
      const all = JSON.parse(localStorage.getItem(bookingSharedKey) || "[]"), others = Array.isArray(all) ? all.filter(item => item.personalEmail !== String(activeDemoAccount?.email || "").toLowerCase()) : [];
      const own = requests.map(row => ({ ...row, id: `${String(activeDemoAccount?.email || "").toLowerCase()}:${row.id}`, sourceId: row.id, personalEmail: String(activeDemoAccount?.email || "").toLowerCase(), personalName: activeDemoAccount?.displayName || activeDemoAccount?.name || "Personal User", therapistEmail: row.therapistEmail || "", kind: "individual" }));
      localStorage.setItem(bookingSharedKey, JSON.stringify([...others, ...own])); syncTherapistTransactions(requests); return saved;
    } catch (_) { return false; }
  };
  function validatePersonalSlot(request, date = request.date, time = request.time) { const api = window.NafasTherapistState; let accounts = {}; try { accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {} const therapist = accounts[String(request.therapistEmail || "").toLowerCase()] || {}, read = key => { try { const rows = JSON.parse(localStorage.getItem(key) || "[]"); return Array.isArray(rows) ? rows : []; } catch (_) { return []; } }; return api?.validateAppointmentSlot([...read(bookingSharedKey), ...read("nafas.familyConsultations.v1"), ...read("nafas.publishedGroupSessions.v1")], { date, time, durationMinutes: Number(request.therapistSnapshot?.durationMinutes) || 50 }, therapist.therapistProfile || {}, [request.id, `${String(activeDemoAccount?.email || "").toLowerCase()}:${request.id}`, request.sourceId, request.sharedId]) || { ok: false }; }
  const assignedPanel = document.getElementById("assigned-therapist");
  function renderAssignedTherapist() {
    if (!assignedTherapistName) { assignedPanel.hidden = true; return; }
    assignedPanel.hidden = false;
    document.getElementById("assigned-title").textContent = t("My Therapist");
    document.getElementById("assigned-therapist-copy").textContent = `${assignedTherapistName} · ${t("Assigned in the demo account. Browsing and consultation requests do not change this assignment.")}`;
    document.getElementById("assigned-therapist-copy").dataset.i18nIgnore = "";
    document.getElementById("assigned-therapist-actions").hidden = false;
  }
  renderAssignedTherapist();

  function activeLocale() {
    return window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar" : "en";
  }

  function formatRequestDate(value) {
    return new Date(value + "T12:00:00").toLocaleDateString(activeLocale(), {
      year: "numeric", month: "long", day: "numeric"
    });
  }

  function formatRequestTime(value) {
    const parts = value.split(":");
    return new Date(2000, 0, 1, Number(parts[0]), Number(parts[1]))
      .toLocaleTimeString(activeLocale(), { hour: "numeric", minute: "2-digit" });
  }

  // Request metadata is namespaced per Personal User; no shared conversation/journal content is included.
  // Consultation requests are rendered by MVC; legacy browser records are never authoritative.
  let requests = [];
  let nextRequestId = requests.reduce((next, row) => Math.max(next, Number(row.id) || 0), 0) + 1;

  // Set the earliest allowed booking date to today.
  function getLocalDateString() {
    const now = new Date();

    const year = now.getFullYear();
    const month = String(now.getMonth() + 1).padStart(2, "0");
    const day = String(now.getDate()).padStart(2, "0");

    return `${year}-${month}-${day}`;
  }

  sessionDate.min = getLocalDateString();
  bookingKind.addEventListener("change", () => {
    document.getElementById("booking-heading").textContent = t(bookingKind.value === "video" ? "Request Video Session" : "Request Initial Consultation");
  });

  // Display feedback messages.
  function showMessage(element, message, isError = false) {
    element.textContent = message;
    element.classList.toggle("error", isError);
  }

  function updateSessionFormats() {
    const card = [...document.querySelectorAll("#approved-therapist-listings .therapist-card, #sponsored-therapist-listings .therapist-card")].find(item => item.dataset.therapist === therapistSelect.value);
    const clinic = card?.dataset.clinicAddress || "";
    const formats = card?.dataset.formats || "";
    const supportsInPerson = Boolean(clinic) && /in[\s-]?person|clinic/i.test(formats);
    const inPersonOption = [...sessionType.options].find(option => option.value === "In person");
    if (inPersonOption) inPersonOption.disabled = !supportsInPerson;
    if (!supportsInPerson && sessionType.value === "In person") sessionType.value = "Online";
    const note = document.getElementById("clinic-address-note");
    if (note) { note.hidden = !therapistSelect.value || supportsInPerson; note.textContent = clinic ? t("This therapist listing only offers online sessions.") : t("In person requires a clinic address provided in the approved listing."); }
  }
  therapistSelect.addEventListener("change", updateSessionFormats);
  sessionType.addEventListener("change", updateSessionFormats);

  // Reflection text is not scanned or classified by this frontend.
  if (reflectionSafetyMessage) reflectionSafetyMessage.hidden = true;

  function prepareBooking(therapist, kind) {
    const listed = [...document.querySelectorAll("#approved-therapist-listings .therapist-card, #sponsored-therapist-listings .therapist-card")].some(card => card.dataset.therapist === therapist);
    if (therapist && !listed) { showMessage(bookingMessage, "This therapist does not currently have an approved, active directory listing.", true); return; }
    if (therapist) therapistSelect.value = therapist;
    updateSessionFormats();
    bookingKind.value = kind || "consultation";
    document.getElementById("booking-heading").textContent = t(kind === "video" ? "Request Video Session" : "Request Initial Consultation");
    openTab("sessions-tab");
    therapistSelect.focus();
  }

  let currentProfileCard = null;
  function openProfile(card) {
    currentProfileCard = card;
    const name = card.dataset.therapist || card.querySelector("h3")?.textContent || "";
    const role = card.querySelector(".therapist-role")?.textContent || t("Therapist");
    const bio = card.dataset.bio || card.querySelector(".therapist-bio")?.textContent || t("Profile details are limited in this demo directory.");
    const fictional = card.classList.contains("fictional-profile");
    document.getElementById("profile-dialog-name").textContent = name;
    document.getElementById("profile-dialog-name").dataset.i18nIgnore = "";
    document.getElementById("profile-dialog-title").textContent = fictional ? t(role) : role;
    document.getElementById("profile-dialog-badge").textContent = t(fictional ? "Fictional demo profile · Not verified" : "Provider listing · Credential verification not established here");
    document.getElementById("profile-dialog-badge").className = `profile-verification ${fictional ? "fictional-badge" : "listing-badge"}`;
    const initials = name.split(/\s+/).filter(part => part && part !== "Dr.").slice(0, 2).map(part => part[0]).join("").toUpperCase();
    document.getElementById("profile-dialog-avatar").textContent = initials || "NA";
    const localizedDemoText = value => fictional ? t(value) : value;
    document.getElementById("profile-dialog-specialty").textContent = localizedDemoText(card.dataset.specialtyLabel || card.querySelector(".therapist-bio")?.textContent || "Details not provided in this demo listing.");
    document.getElementById("profile-dialog-qualification").textContent = card.dataset.qualification ? localizedDemoText(card.dataset.qualification) : t("Qualification details not provided in this demo listing.");
    document.getElementById("profile-dialog-credentials").textContent = t(card.dataset.credentials || "Credential verification is not established by this demo listing.");
    document.getElementById("profile-dialog-experience").textContent = card.dataset.experience ? localizedDemoText(card.dataset.experience) : t("Experience details not provided in this demo listing.");
    document.getElementById("profile-dialog-languages").textContent = card.dataset.languages || t("Languages not provided");
    document.getElementById("profile-dialog-formats").textContent = card.dataset.formats || t("Formats not provided");
    document.getElementById("profile-dialog-availability").textContent = card.dataset.availability || card.dataset.availableTimes || t("Availability not provided");
    document.getElementById("profile-dialog-duration").textContent = card.dataset.duration ? `${card.dataset.duration} ${t("minutes")}` : t("Duration not provided");
    document.getElementById("profile-dialog-clinic").textContent = card.dataset.clinicAddress || t("Clinic address not provided");
    document.getElementById("profile-dialog-bio").textContent = localizedDemoText(bio);
    document.getElementById("profile-dialog-price").textContent = card.dataset.price ? localizedDemoText(card.dataset.price) : t("Sample price not provided");
    document.getElementById("profile-request-consultation").onclick = () => { profileDialog.close(); prepareBooking(name, "consultation"); };
    if (!profileDialog.open) profileDialog.showModal();
  }

  document.addEventListener("click", event => {
    const card = event.target.closest(".therapist-card");
    if (event.target.closest(".view-therapist-profile") && card) { openProfile(card); return; }
    const requestButton = event.target.closest(".book-therapist,.listing-request-button");
    if (requestButton && card) prepareBooking(requestButton.dataset.therapist || card.dataset.therapist, "consultation");
  });

  // Published group sessions use an explicit Admin + therapist contract and a browser-only seat ledger.
  const groupRoot = document.getElementById("published-group-sessions");
  let groupBookings = personalState?.read("groupBookings", []) || [];
  if (!Array.isArray(groupBookings)) groupBookings = [];
  const groupLedgerKey = "nafas.groupSeatLedger.v1";
  let groupExpiryTimer = null;
  function readGroupLedger() { try { const data = JSON.parse(localStorage.getItem(groupLedgerKey) || "{}"); return data && typeof data === "object" ? data : {}; } catch (_) { return {}; } }
  function saveGroupLedger(data) { try { localStorage.setItem(groupLedgerKey, JSON.stringify(data)); return true; } catch (_) { return false; } }
  function persistGroups() { return Boolean(personalState?.write("groupBookings", groupBookings)); }
  function syncGroupTransaction(group, booking) { if (!booking?.paidAt || !group?.therapistEmail || !group.id) return false; let rows=[]; try { rows=JSON.parse(localStorage.getItem("nafas.therapistTransactions.v1")||"[]"); } catch (_) {} if (!Array.isArray(rows)) rows=[]; const id="group-"+group.id+"-"+booking.id; if(rows.some(row=>row.id===id))return true; const amount=Number(booking.priceSnapshotJod??group.priceSnapshotJod??group.approvedPriceJod??group.priceJod), rate=Number(group.commissionPercent), configured=group.commissionSnapshotConfigured===true&&Number.isFinite(rate)&&rate>=0&&rate<=100; if(!Number.isFinite(amount)||amount<=0)return false; rows.push({id,bookingId:booking.id,groupId:group.id,therapistEmail:String(group.therapistEmail).toLowerCase(),personalEmail:String(activeDemoAccount?.email||"").trim().toLowerCase(),source:"group-session",amountJod:amount,commissionPercent:configured?rate:null,commissionSnapshotConfigured:configured,status:"pending",paidAt:booking.paidAt,demo:true}); try { localStorage.setItem("nafas.therapistTransactions.v1",JSON.stringify(rows)); return true; } catch (_) { return false; } }
  function requestGroupRefund(group, booking, percent) { if(!booking?.paidAt)return; let rows=[];try{rows=JSON.parse(localStorage.getItem("nafas.therapistTransactions.v1")||"[]");}catch(_){} if(!Array.isArray(rows))return; const id="group-"+group.id+"-"+booking.id,transaction=rows.find(row=>row.id===id);if(!transaction||transaction.refundId||transaction.refundDecision)return;transaction.status=Number(percent)>0?"refund-requested":"completed";transaction.refundPercent=Number(percent)||0;transaction.refundReason="group participant cancellation";if(!(Number(percent)>0))transaction.completedAt=new Date().toISOString();try{localStorage.setItem("nafas.therapistTransactions.v1",JSON.stringify(rows));}catch(_){} }
  function renderGroups() {
    if (!groupRoot) return;
    if (groupRoot.dataset.serverGroupDirectory === "true") return;
    if (groupExpiryTimer) window.clearTimeout(groupExpiryTimer);
    let expiredOffer = false;
    const ledgerBeforeRender = readGroupLedger();
    groupBookings.forEach(item => {
      const seat = ledgerBeforeRender[item.groupId];
      if (item.status === "seat-offered" && Date.parse(item.offerExpiresAt || "") <= Date.now()) { item.status = "waitlisted"; if (seat) seat.holds = (seat.holds || []).filter(hold => hold.bookingId !== item.id); expiredOffer = true; }
      if (item.status === "pending-therapist-approval" && seat && !(seat.holds || []).some(hold => hold.bookingId === item.id && Number(hold.expiresAt) > Date.now())) {
        item.status = "waitlisted";
        const queue = seat.waitlist || (seat.waitlist = []); if (!queue.includes(item.id)) queue.push(item.id);
        expiredOffer = true;
      }
    });
    if (expiredOffer) { saveGroupLedger(ledgerBeforeRender); persistGroups(); }
    let rows = [], providerAccounts = {};
    try { rows = JSON.parse(localStorage.getItem("nafas.publishedGroupSessions.v1") || "[]"); } catch (_) {}
    try { providerAccounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {}
    rows = Array.isArray(rows) ? rows.filter(row => {
      const provider = providerAccounts[String(row?.therapistEmail || "").toLowerCase()];
      return row && row.id && row.status === "published" && row.adminApproved === true && row.therapistApproved === true && (row.approvedPriceStatus === "approved" || row.priceApproval === "approved") && Number.isFinite(Number(row.approvedPriceJod ?? row.priceSnapshotJod ?? row.priceJod)) && Number(row.approvedPriceJod ?? row.priceSnapshotJod ?? row.priceJod) > 0 && Date.parse(row.startsAt || "") > Date.now() && Number(row.capacity) > 0 && provider?.role === "therapist" && provider.therapistApplication?.status === "approved" && provider.therapistDirectoryListing?.enabled === true;
    }) : [];
    groupRoot.replaceChildren();
    if (!rows.length) { const empty = document.createElement("p"); empty.className = "listing-empty"; empty.textContent = t("No published, admin-approved group sessions are available in this demo."); groupRoot.append(empty); return; }
    rows.forEach(row => {
      const card = document.createElement("article"); card.className = "group-card"; card.dataset.groupId = String(row.id || "");
      const title = document.createElement("h3"); title.textContent = String(row.title || "Group session");
      const desc = document.createElement("p"); desc.textContent = String(row.description || "Details not provided.");
      const kind = document.createElement("p"); kind.textContent = window.NafasPersonalI18n?.t(row.type === "open-sharing" ? "Open sharing · audio only" : "Topic discussion · audio only") || (row.type === "open-sharing" ? "Open sharing · audio only" : "Topic discussion · audio only");
      const meta = document.createElement("p"); meta.className = "group-meta"; meta.textContent = `${row.therapistName || "Approved facilitator"} · ${new Date(row.startsAt).toLocaleString(activeLocale(), { dateStyle: "medium", timeStyle: "short" })}`;
      const seatCount = (current => (current.confirmed || []).length + (current.holds || []).filter(hold => Number(hold.expiresAt) > Date.now()).length)(readGroupLedger()[row.id] || { confirmed: [], holds: [] });
      const facts = document.createElement("p"); facts.className = "group-facts"; facts.textContent = `${Math.max(0, Number(row.capacity) - seatCount)} ${t("seats available")} · ${Number(row.durationMinutes) || 60} ${t("minutes")} · ${Number(row.approvedPriceJod??row.priceSnapshotJod??row.priceJod).toFixed(2)} JOD`;
      const request = document.createElement("button"); request.type = "button"; request.className = "outline-button"; request.textContent = seatCount >= Number(row.capacity) ? t("Request Waitlist") : t("Request to Join");
      const prior = groupBookings.find(item => item.groupId === row.id);
      const currentSeat = readGroupLedger()[row.id] || { confirmed: 0, waitlist: [] };
      const existingHold = (currentSeat.holds || []).find(hold => prior && hold.bookingId === prior.id && Number(hold.expiresAt) > Date.now());
      if (prior?.status === "waitlisted" && existingHold) { prior.status = "seat-offered"; prior.offerExpiresAt = new Date(existingHold.expiresAt).toISOString(); persistGroups(); }
      request.disabled = Boolean(prior);
      request.addEventListener("click", () => {
        const latestBookings = personalState?.read("groupBookings", []);
        if (Array.isArray(latestBookings)) groupBookings = latestBookings;
        if (groupBookings.some(item => item.groupId === row.id && !["cancelled", "declined", "completed"].includes(item.status))) {
          showMessage(groupMessage, "A request already exists for this demo session.", true); renderGroups(); return;
        }
        if (!window.NafasPersonalState?.hasPaidMembership(subscriptionForUser())) { showMessage(groupMessage, "A paid membership with remaining access is required to join groups.", true); return; }
        const booking = { id: `g-${Date.now()}-${Math.random().toString(36).slice(2, 9)}`, groupId: row.id, title: row.title, priceSnapshotJod:Number(row.approvedPriceJod??row.priceSnapshotJod??row.priceJod), status: "pending-therapist-approval", createdAt: new Date().toISOString() };
        const ledger = readGroupLedger(); const allocation = personalState.joinGroupQueue(ledger, row.id, booking.id, row.capacity, Date.now());
        if (allocation.status === "duplicate") { showMessage(groupMessage, "A request already exists for this demo session.", true); return; }
        booking.status = allocation.status; booking.waitlistPosition = allocation.position;
        const previousLedger = readGroupLedger();
        if (!saveGroupLedger(allocation.ledger)) { showMessage(groupMessage, "Could not save demo group request.", true); return; }
        groupBookings.push(booking);
        if (!persistGroups()) {
          groupBookings.pop(); saveGroupLedger(previousLedger);
          showMessage(groupMessage, "Could not save demo group request in this browser.", true); return;
        }
        renderGroups(); showMessage(groupMessage, booking.status === "waitlisted" ? `Added to the ordered demo waitlist, position ${booking.waitlistPosition}.` : "Join request saved locally; facilitator approval is still required.");
      });
      const tools = document.createElement("div"); tools.className = "group-actions";
      if (prior?.status === "approved-awaiting-payment") { const pay = document.createElement("button"); pay.type = "button"; pay.textContent = "Simulate group payment"; pay.addEventListener("click", () => { if (!window.confirm(t("Simulate group payment? No money will be charged."))) return; const allocation = personalState.confirmGroupSeat(readGroupLedger(), row.id, prior.id, row.capacity, Date.now()); prior.status = allocation.status; if (prior.status === "confirmed") { prior.paidAt = new Date().toISOString(); prior.paymentStatus = "simulated-succeeded"; } else prior.waitlistPosition = allocation.ledger[row.id]?.waitlist?.length || 0; if (!saveGroupLedger(allocation.ledger)) return; persistGroups(); if(prior.status==="confirmed")syncGroupTransaction(row,prior); renderGroups(); }); tools.append(pay); }
      if (prior?.status === "confirmed" && prior.paidAt) syncGroupTransaction(row, prior);
      if (prior?.status === "seat-offered") { const payOffer = document.createElement("button"); payOffer.type = "button"; payOffer.textContent = "Accept offered seat · mock payment"; payOffer.addEventListener("click", () => { const now = Date.now(), starts = Date.parse(row.startsAt || ""), expiry = Date.parse(prior.offerExpiresAt || ""); if (!Number.isFinite(expiry) || now >= expiry || now >= starts) { renderGroups(); return; } if (!window.confirm(t("Accept this offered seat with mock payment? No money will be charged."))) return; const allocation = personalState.confirmGroupSeat(readGroupLedger(), row.id, prior.id, row.capacity, now); prior.status = allocation.status; if (prior.status === "confirmed") { prior.paidAt = new Date().toISOString(); prior.paymentStatus = "simulated-succeeded"; } if (!saveGroupLedger(allocation.ledger)) return; persistGroups(); if(prior.status==="confirmed")syncGroupTransaction(row,prior); renderGroups(); }); tools.append(payOffer); const expire = document.createElement("p"); expire.textContent = `${t("Offer expires")}: ${prior.offerExpiresAt}`; tools.append(expire); }
      if (prior?.status === "confirmed" && prior.paymentStatus === "simulated-succeeded" && prior.paidAt) { const roomButton = document.createElement("button"); roomButton.type = "button"; roomButton.textContent = "Open audio room demo"; roomButton.addEventListener("click", () => { const api = window.NafasTherapistState, rooms = api?.readShared("groupRooms", []) || [], room = rooms.find(item => item.groupId === row.id); activeGroupRoomContext = { groupId: row.id, booking: { ...prior, personalEmail: String(activeDemoAccount?.email || "").toLowerCase() } }; const panel = document.getElementById("group-room"); panel.hidden = false; document.getElementById("group-room-status").textContent = room?.status === "open" ? "Room is open. Join with your nickname; no audio is transmitted." : "The therapist has not opened this room, or the room is closed."; const participant = room?.participants?.[prior.id]; document.getElementById("group-room-join").hidden = Boolean(participant?.joined); document.getElementById("group-room-leave").hidden = !participant?.joined; document.getElementById("group-room-join").disabled = room?.status !== "open" || Boolean(participant?.removed); document.getElementById("group-room-nickname-display").textContent = participant?.nickname || roomNickname?.value?.trim() || "Guest"; }); tools.append(roomButton); }
      if (prior) {
        const waitlistIndex = prior.status === "waitlisted" ? (currentSeat.waitlist || []).indexOf(prior.id) : -1;
        const status = document.createElement("p"); status.textContent = `${t("Your request")}: ${t(prior.status)}${waitlistIndex >= 0 ? ` · ${t("Waitlist position")}: ${waitlistIndex + 1}` : ""}`; tools.append(status);
        if (!["cancelled", "declined", "completed"].includes(prior.status)) {
          const cancelGroup = document.createElement("button"); cancelGroup.type = "button"; cancelGroup.className = "outline-button"; cancelGroup.textContent = t("Cancel group request");
          cancelGroup.addEventListener("click", () => {
            if (!window.confirm(t("Cancel this group request and release its seat or waitlist place?"))) return;
            const allocation = personalState.releaseGroupSeat(readGroupLedger(), row.id, prior.id);
            if (!saveGroupLedger(allocation.ledger)) { showMessage(groupMessage, t("Could not save this cancellation in the demo."), true); return; }
            prior.status = "cancelled";
            if (prior.paidAt) { const percent = personalState.refundPercentage(Date.parse(row.startsAt) - Date.now()); prior.refundPercent=percent; prior.refundStatus = `${percent}% mock refund requested`; requestGroupRefund(row,prior,percent); }
            persistGroups(); renderGroups();
          }); tools.append(cancelGroup);
        }
        if (prior.refundStatus) { const refund = document.createElement("p"); refund.textContent = `${t("Refund status · demo")}: ${prior.refundStatus}`; tools.append(refund); }
      }
      card.append(title, desc, kind, meta, facts, request, tools); groupRoot.append(card);
    });
    renderUpcoming();
    const nextGroupExpiry = groupBookings.filter(item => ["pending-therapist-approval", "seat-offered"].includes(item.status)).map(item => item.status === "seat-offered" ? Date.parse(item.offerExpiresAt || "") : Date.parse((readGroupLedger()[item.groupId]?.holds || []).find(hold => hold.bookingId === item.id)?.expiresAt || "")).filter(value => Number.isFinite(value) && value > Date.now()).sort((a, b) => a - b)[0];
    if (nextGroupExpiry) groupExpiryTimer = window.setTimeout(renderGroups, Math.max(50, nextGroupExpiry - Date.now() + 20));
  }
  function subscriptionForUser() { try { const accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); return accounts[String(activeDemoAccount?.email || "").trim().toLowerCase()]?.subscription; } catch (_) { return null; } }
  renderGroups();
  window.addEventListener("storage", event => { if (["nafas.publishedGroupSessions.v1", "nafas.groupSeatLedger.v1"].includes(event.key)||String(event.key||"").endsWith(":groupBookings")) renderGroups(); });
  const topicList = document.getElementById("group-topic-list");
  const topicFeedback = document.getElementById("group-topic-feedback");
  const topicSuggestions = personalState?.read("groupTopicSuggestions", []);
  (Array.isArray(topicSuggestions) ? topicSuggestions : []).forEach(item => { const row = document.createElement("li"); row.textContent = item.text; topicList?.append(row); });
  document.getElementById("group-topic-form")?.addEventListener("submit", event => {
    event.preventDefault(); const input = document.getElementById("group-topic"), value = input.value.trim(); if (!value) return;
    const suggestions = personalState?.read("groupTopicSuggestions", []);
    const next = [...(Array.isArray(suggestions) ? suggestions : []), { text: value, createdAt: new Date().toISOString() }].slice(-40);
    if (!personalState?.write("groupTopicSuggestions", next)) { topicFeedback.textContent = t("Topic suggestion could not be saved in this browser."); return; }
    const row = document.createElement("li"); row.textContent = value; topicList?.append(row); input.value = ""; topicFeedback.textContent = t("Topic suggestion saved locally; no journal or AI content was used.");
  });
  let activeGroupRoomContext = null;
  const roomNickname = document.getElementById("group-room-nickname");
  roomNickname?.addEventListener("input", () => { document.getElementById("group-room-nickname-display").textContent = roomNickname.value.trim().slice(0, 24) || "Guest"; });
  function updateCurrentGroupRoom(action) { const api = window.NafasTherapistState, context = activeGroupRoomContext; if (!api || !context || activeDemoAccount?.role !== "user" || !activeDemoAccount?.email) return null; const currentBooking = groupBookings.find(item => item.id === context.booking.id && item.status === "confirmed" && item.paymentStatus === "simulated-succeeded" && item.paidAt); if (!currentBooking) return null; const booking = { ...currentBooking, personalEmail: String(activeDemoAccount.email).toLowerCase() }, rooms = api.readShared("groupRooms", []) || [], room = rooms.find(item => item.groupId === context.groupId), next = room && api.updateGroupRoom(room, action, activeDemoAccount.email, booking, roomNickname?.value?.trim()); if (!next || !api.writeShared("groupRooms", rooms.map(item => item.groupId === next.groupId ? next : item))) return null; return next; }
  document.getElementById("group-room-join")?.addEventListener("click", event => { const next = updateCurrentGroupRoom("join"); if (!next) { document.getElementById("group-room-status").textContent = "Join is available only to the paid confirmed booking owner while the room is open."; return; } event.currentTarget.hidden = true; document.getElementById("group-room-leave").hidden = false; document.getElementById("group-room-status").textContent = "In room · frontend simulation only; no audio transmitted or recorded."; const participant = next.participants[activeGroupRoomContext.booking.id], display = document.getElementById("group-room-nickname-display"), mic = document.getElementById("group-mic-toggle"), listener = document.getElementById("group-listener-toggle"); display.textContent = participant.nickname; mic.textContent = participant.muted ? "Unmute (simulation only)" : "Mute (simulation only)"; mic.setAttribute("aria-pressed", String(participant.muted)); listener.textContent = participant.listenOnly ? "Exit listening-only mode" : "Listen only"; listener.setAttribute("aria-pressed", String(participant.listenOnly)); });
  document.getElementById("group-room-leave")?.addEventListener("click", event => { const next = updateCurrentGroupRoom("leave"); if (!next) return; event.currentTarget.hidden = true; document.getElementById("group-room-join").hidden = false; document.getElementById("group-room-status").textContent = "You left the room. You may rejoin while it remains open."; });
  document.getElementById("group-mic-toggle")?.addEventListener("click", event => { const next = updateCurrentGroupRoom("mute"); if (!next) return; const participant = next.participants[activeGroupRoomContext.booking.id]; event.currentTarget.setAttribute("aria-pressed", String(participant.muted)); event.currentTarget.textContent = participant.muted ? "Unmute (simulation only)" : "Mute (simulation only)"; });
  document.getElementById("group-listener-toggle")?.addEventListener("click", event => { const next = updateCurrentGroupRoom("listen-only"); if (!next) return; const participant = next.participants[activeGroupRoomContext.booking.id]; event.currentTarget.setAttribute("aria-pressed", String(participant.listenOnly)); event.currentTarget.textContent = participant.listenOnly ? "Exit listening-only mode" : "Listen only"; });
  window.addEventListener("storage", event => { const api = window.NafasTherapistState, bookingKey = `nafas.personal.v1:${String(activeDemoAccount?.email||"").toLowerCase()}:groupBookings`; if (!activeGroupRoomContext || !api || (event.key !== api.sharedKeys.groupRooms && event.key !== bookingKey)) return; if (event.key === bookingKey) { const latest = personalState.read("groupBookings", []); groupBookings = Array.isArray(latest) ? latest : []; } const room = (api.readShared("groupRooms", []) || []).find(item => item.groupId === activeGroupRoomContext.groupId), seat = groupBookings.find(item => item.id === activeGroupRoomContext.booking.id), participant = room?.participants?.[activeGroupRoomContext.booking.id], allowed = seat?.status === "confirmed" && seat.paymentStatus === "simulated-succeeded" && Boolean(seat.paidAt) && room?.status === "open" && !participant?.removed; document.getElementById("group-room-join").disabled = !allowed; if (!allowed) { document.getElementById("group-room-leave").hidden = true; document.getElementById("group-room-join").hidden = false; document.getElementById("group-room-status").textContent = participant?.removed ? "You were removed from this room." : "The room is closed or this paid booking is no longer eligible."; } });
  const moderation = document.getElementById("group-moderation-tools");
  if (moderation && activeDemoAccount?.role === "therapist") {
    try { const accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); const own = accounts[String(activeDemoAccount.email || "").toLowerCase()]; moderation.hidden = !(own?.therapistApplication?.status === "approved" && own?.therapistDirectoryListing?.enabled === true); } catch (_) { moderation.hidden = true; }
  }
  document.getElementById("group-mute-participant")?.addEventListener("click", () => { const status = document.getElementById("group-moderation-status"); status.textContent = "Participant muted in this visual demo only. No media exists to mute."; });

  // Character count for additional session notes.
  sessionNote.addEventListener("input", function () {
    noteCount.textContent = sessionNote.value.length;
  });

  // Render requests safely using DOM elements and textContent.
  let roomRefreshTimer = null;
  function renderUpcoming() {
    const root = document.getElementById("upcoming-session-list"); if (!root) return;
    root.replaceChildren();
    const serverDirectory = document.getElementById("published-group-sessions")?.dataset.serverGroupDirectory === "true";
    let groups = []; if (!serverDirectory) { try { groups = JSON.parse(localStorage.getItem("nafas.publishedGroupSessions.v1") || "[]"); } catch (_) {} }
    const futureIndividual = requests.filter(row => ["confirmed", "pending-therapist-approval", "approved-awaiting-payment", "proposed-time"].includes(row.status) && Date.parse(`${row.proposedDate || row.date}T${row.proposedTime || row.time}`) > Date.now());
    const futureGroups = serverDirectory ? [] : groupBookings.filter(row => !["cancelled", "declined", "completed"].includes(row.status)).map(booking => ({ ...booking, group: groups.find(group => group.id === booking.groupId) })).filter(row => row.group && Date.parse(row.group.startsAt) > Date.now());
    if (!futureIndividual.length && !futureGroups.length) {
      const empty = document.createElement("div"); empty.className = "upcoming-empty";
      empty.innerHTML = '<svg viewBox="0 0 120 96" aria-hidden="true"><rect x="20" y="16" width="80" height="66" rx="12"/><path d="M38 10v14m44-14v14M20 34h80m-58 18 9 9 20-20"/></svg>';
      const copy = document.createElement("div"), title = document.createElement("h3"), description = document.createElement("p"), button = document.createElement("button");
      title.textContent = t("Nothing scheduled yet"); description.textContent = t("Explore therapist sessions or support groups to find an option that feels right."); button.type = "button"; button.className = "primary-button"; button.textContent = t("Explore available sessions"); button.addEventListener("click", () => openTab("find-tab")); copy.append(title, description, button); empty.append(copy); root.append(empty); return;
    }
    futureIndividual.forEach(row => { const card = document.createElement("article"); card.className = "upcoming-item"; const name = document.createElement("strong"); name.textContent = row.therapist; const date = document.createElement("span"); date.textContent = `${formatRequestDate(row.proposedDate || row.date)} · ${formatRequestTime(row.proposedTime || row.time)}`; const state = document.createElement("span"); state.className = "request-status"; state.textContent = t(row.status); const manage = document.createElement("button"); manage.type = "button"; manage.className = "text-button"; manage.textContent = t("Manage booking"); manage.addEventListener("click", () => openTab("sessions-tab")); card.append(name, date, state, manage); root.append(card); });
    futureGroups.forEach(row => { const card = document.createElement("article"); card.className = "upcoming-item"; const name = document.createElement("strong"); name.textContent = row.group.title; const date = document.createElement("span"); date.textContent = new Date(row.group.startsAt).toLocaleString(activeLocale(), { dateStyle: "medium", timeStyle: "short" }); const state = document.createElement("span"); state.className = "request-status"; state.textContent = t(row.status); const manage = document.createElement("button"); manage.type = "button"; manage.className = "text-button"; manage.textContent = t("Manage booking"); manage.addEventListener("click", () => openTab("support-tab")); card.append(name, date, state, manage); root.append(card); });
  }
  function renderRequests() {
    requestList.replaceChildren();

    if (requests.length === 0) {
      const emptyState = document.createElement("div");
      emptyState.className = "empty-state";

      const symbol = document.createElement("div");
      symbol.className = "empty-icon";
      symbol.textContent = "—";

      const heading = document.createElement("h3");
      heading.textContent = t("No requests yet");

      const description = document.createElement("p");
      description.textContent =
        t("Your session requests will appear here after submission.");

      emptyState.append(symbol, heading, description);
      requestList.appendChild(emptyState);
      document.getElementById("session-room").hidden = true;
      renderAcceptedChats();
      renderUpcoming();

      return;
    }

    requests.forEach(function (request) {
      const card = document.createElement("article");
      card.className = "request-card";

      const heading = document.createElement("h3");
      heading.textContent = request.therapist;
      heading.dataset.i18nIgnore = "";

      const date = document.createElement("p");
      date.textContent = `${t("Preferred date:")} ${formatRequestDate(request.date)}`;

      const time = document.createElement("p");
      time.textContent = `${t("Preferred time:")} ${formatRequestTime(request.time)}`;

      const format = document.createElement("p");
      format.textContent = `${t("Format:")} ${t(request.type)}`;

      const requestKind = document.createElement("p");
      requestKind.textContent = `${t("Request type:")} ${t(request.kind === "video" ? "Video session" : "Initial consultation")}`;
      const payment = document.createElement("p");
      payment.className = "payment-status";
      payment.textContent = request.kind === "consultation"
        ? t("Payment status: no payment collected · proposed free consultation policy only")
        : `${t("Payment status: not collected · sample price")} ${request.samplePriceIsDemo ? t(request.samplePrice) : (request.samplePrice || t("Sample price not provided"))}`;

      card.append(heading, date, time, requestKind, format, payment);

      if (request.note) {
        const note = document.createElement("p");
        const label = document.createElement("span");
        label.textContent = `${t("Additional notes:")} `;
        const value = document.createElement("span");
        value.textContent = request.note;
        value.dataset.i18nIgnore = "";
        note.append(label, value);
        card.appendChild(note);
      }

      const status = document.createElement("span");
      status.className = "request-status";
      if (request.status === "Pending") request.status = "pending-therapist-approval";
      status.textContent = `${t(request.status || "pending-therapist-approval")} · ${t("Demo status · Not a confirmed booking")}`;

      const statusText = document.createElement("p"); statusText.className = "request-status"; statusText.textContent = `${t(request.status || "pending-therapist-approval")} · ${t("The therapist updates this request from their portal.")}`; card.append(statusText);
      if (request.status === "confirmed" && request.rescheduleStatus === "pending-user-confirmation" && request.rescheduleProposal) {
        const proposed = document.createElement("p"); proposed.textContent = `${t("Therapist proposed a new time")}: ${request.rescheduleProposal.date} ${request.rescheduleProposal.time}. ${t("Your current confirmed time remains unchanged until you accept.")}`; card.append(proposed);
        const accept = document.createElement("button"); accept.type = "button"; accept.className = "primary-button"; accept.textContent = t("Accept proposed reschedule");
        accept.addEventListener("click", () => { const shared = window.NafasTherapistState, rows = shared?.readShared("bookings", []) || [], email = String(activeDemoAccount?.email || "").toLowerCase(), current = rows.find(row => row.sourceId === request.id && row.personalEmail === email); if (!current || !shared) return; if (!validatePersonalSlot(current, current.rescheduleProposal.date, current.rescheduleProposal.time).ok) { window.alert(t("That proposed time is no longer available. Your current confirmed booking remains unchanged.")); return; } const updated = shared.updateReschedule(current, "accept"); if (!updated || !shared.writeShared("bookings", rows.map(row => row.id === current.id ? updated : row))) return; Object.assign(request, updated, { id: request.id }); persistRequests(); renderRequests(); });
        const decline = document.createElement("button"); decline.type = "button"; decline.className = "outline-button"; decline.textContent = t("Decline proposed reschedule");
        decline.addEventListener("click", () => { const shared = window.NafasTherapistState, rows = shared?.readShared("bookings", []) || [], email = String(activeDemoAccount?.email || "").toLowerCase(), current = rows.find(row => row.sourceId === request.id && row.personalEmail === email); if (!current || !shared) return; const updated = shared.updateReschedule(current, "reject"); if (!updated || !shared.writeShared("bookings", rows.map(row => row.id === current.id ? updated : row))) return; Object.assign(request, updated, { id: request.id }); persistRequests(); renderRequests(); });
        card.append(accept, decline);
      }
      if (request.status === "proposed-time") {
        const proposal = document.createElement("p"); proposal.textContent = `${t("Proposed time")} · ${request.proposedDate || request.date} ${request.proposedTime || request.time}`; card.append(proposal);
        const confirmTime = document.createElement("button"); confirmTime.type = "button"; confirmTime.textContent = t("Confirm proposed time");
        confirmTime.addEventListener("click", () => { if (!window.confirm(t("Accept the proposed time?"))) return; const proposedDate = request.proposedDate || request.date, proposedTime = request.proposedTime || request.time; if (!validatePersonalSlot(request, proposedDate, proposedTime).ok) { window.alert(t("That proposed time is no longer available. Choose another time with the therapist.")); return; } request.date = proposedDate; request.time = proposedTime; Object.assign(request, personalState.transitionBooking(request, "confirm-proposed-time")); persistRequests(); renderRequests(); }); card.append(confirmTime);
        const declineTime = document.createElement("button"); declineTime.type = "button"; declineTime.className = "outline-button"; declineTime.textContent = t("Decline proposed time");
        declineTime.addEventListener("click", () => { if (!window.confirm(t("Decline this proposed time?"))) return; Object.assign(request, personalState.transitionBooking(request, "decline-proposal")); persistRequests(); renderRequests(); }); card.append(declineTime);
      }

      if (request.status === "approved-awaiting-payment") {
        const paymentButton = document.createElement("button"); paymentButton.type = "button"; paymentButton.className = "primary-button"; paymentButton.textContent = t("Simulate payment · demo only");
        paymentButton.addEventListener("click", () => { if (!validatePersonalSlot(request).ok) { window.alert(t("This appointment time is no longer available. Ask the therapist to propose another time.")); return; } if (!window.confirm(t("Simulate a successful demo payment? No money will be charged."))) return; Object.assign(request, personalState.transitionBooking(request, "pay")); persistRequests(); renderRequests(); });
        card.append(paymentButton);
      }
      if (request.status === "confirmed") {
        const reportTechnical = document.createElement("button"); reportTechnical.type = "button"; reportTechnical.className = "outline-button"; reportTechnical.textContent = t("Technical issue · request full mock refund");
        reportTechnical.addEventListener("click", () => { if (!window.confirm(t("Record a technical issue and request a full demo refund?"))) return; request.problemReport = "technical-failure"; Object.assign(request, personalState.transitionBooking(request, "cancel")); request.refundPercent=100; request.status="refund-requested"; persistRequests(); renderRequests(); });
        const reschedule = document.createElement("button"); reschedule.type = "button"; reschedule.textContent = t("Technical issue · request free rescheduling");
        reschedule.addEventListener("click", () => { if (!window.confirm(t("Request free rescheduling for a technical issue? Original appointment remains confirmed until accepted."))) return; Object.assign(request, personalState.transitionBooking(request, "request-reschedule")); persistRequests(); renderRequests(); });
        const therapistCancel = document.createElement("button"); therapistCancel.type = "button"; therapistCancel.textContent = t("Record therapist cancellation · full mock refund");
        therapistCancel.addEventListener("click", () => { if (!window.confirm(t("Record a simulated therapist cancellation and request a full refund?"))) return; request.problemReport = "therapist-cancellation"; Object.assign(request, personalState.transitionBooking(request, "cancel")); persistRequests(); renderRequests(); });
        const exception = document.createElement("button"); exception.type = "button"; exception.textContent = t("Request exceptional refund review · demo");
        exception.addEventListener("click", () => { if (!window.confirm(t("Send this exceptional refund request to Admin review? This demo only records it locally."))) return; request.problemReport = "exceptional"; Object.assign(request, personalState.transitionBooking(request, "cancel")); persistRequests(); renderRequests(); });
        card.append(reportTechnical, reschedule, therapistCancel, exception);
      }
      if (request.status === "completed" && request.paidAt) {
        const authorEmail = String(activeDemoAccount?.email || "").trim().toLowerCase(), sharedId = `${authorEmail}:${request.id}`;
        let reviews = []; try { reviews = JSON.parse(localStorage.getItem("nafas.therapistReviews.v1") || "[]"); } catch (_) {}
        if (!Array.isArray(reviews)) reviews = [];
        const existing = reviews.find(review => review.sessionId === sharedId && review.authorEmail === authorEmail);
        if (existing) { const label = document.createElement("p"); label.textContent = `${t("Review submitted")}: ${existing.rating}/5`; card.append(label); }
        else {
          const reviewForm = document.createElement("form"), ratingLabel = document.createElement("label"), rating = document.createElement("select"), comment = document.createElement("textarea"), submit = document.createElement("button");
          ratingLabel.textContent = t("Rate this completed paid session"); rating.required = true; rating.add(new Option(t("Choose a rating"), "")); for (let score = 5; score >= 1; score--) rating.add(new Option(`${score}/5`, String(score)));
          comment.maxLength = 500; comment.placeholder = t("Optional comment"); submit.type = "submit"; submit.className = "primary-button"; submit.textContent = t("Submit review"); reviewForm.append(ratingLabel, rating, comment, submit);
          reviewForm.addEventListener("submit", event => { event.preventDefault(); const all = (() => { try { const rows = JSON.parse(localStorage.getItem("nafas.therapistReviews.v1") || "[]"); return Array.isArray(rows) ? rows : []; } catch (_) { return []; } })(); const session = { id: sharedId, status: "completed", paymentStatus: "simulated-succeeded", personalEmail: authorEmail, therapistEmail: request.therapistEmail }; const review = window.NafasTherapistState?.submitReview(session, all, Number(rating.value), comment.value); if (!review) return; review.visibility = "published"; try { localStorage.setItem("nafas.therapistReviews.v1", JSON.stringify([...all, review])); persistRequests(); renderRequests(); } catch (_) {} });
          card.append(reviewForm);
        }
      }
      if (request.status === "confirmed" && request.rescheduleStatus === "pending-therapist-approval") {
        const rescheduleStatus = document.createElement("p"); rescheduleStatus.textContent = t("Free rescheduling request pending demo therapist approval."); card.append(rescheduleStatus);
        const proposeReschedule = document.createElement("button"); proposeReschedule.type = "button"; proposeReschedule.textContent = t("Demo: therapist proposes free reschedule");
        proposeReschedule.addEventListener("click", () => {
          if (!window.confirm(t("Record a simulated therapist reschedule proposal?"))) return;
          const date = window.prompt(t("Enter proposed date as YYYY-MM-DD"), request.date), time = window.prompt(t("Enter proposed time as HH:MM"), request.time);
          const updated = personalState.transitionBooking(request, "propose-reschedule", Date.now(), { date, time });
          if (!updated) { window.alert(t("The proposed time must be a valid future date and time.")); return; }
          Object.assign(request, updated); persistRequests(); renderRequests();
        }); card.append(proposeReschedule);
      }

      const removeButton = document.createElement("button");
      removeButton.type = "button";
      removeButton.className = "remove-request";
      removeButton.textContent = ["Pending", "pending-therapist-approval", "proposed-time", "approved-awaiting-payment", "confirmed"].includes(request.status) ? t("Cancel request") : t("Remove request");

      removeButton.addEventListener("click", function () {
        if (["Pending", "pending-therapist-approval", "proposed-time", "approved-awaiting-payment", "confirmed"].includes(request.status)) {
          if (!window.confirm(t("Cancel this demo request?"))) return;
          Object.assign(request, personalState.transitionBooking(request, "cancel"));
        }
        else {
          requests = requests.filter(item => item.id !== request.id);
          if (!requests.some(item => item.therapist === request.therapist && item.status === "Accepted")) conversations.delete(request.therapist);
        }
        persistRequests();
        renderRequests();
      });

      card.append(status, statusLabel, statusSelect, removeButton);
      if (request.refundStatus && request.refundStatus !== "not-applicable" && request.refundStatus !== "not-paid") { const refund = document.createElement("p"); refund.className = "payment-status"; refund.textContent = `${t("Refund status · demo")}: ${request.refundStatus}`; card.append(refund); }
      requestList.appendChild(card);
    });
    const now = Date.now();
    const roomRequest = requests.find(request => request.status === "confirmed" && request.type === "Online" && Number.isFinite(new Date(`${request.date}T${request.time || "00:00"}`).getTime()) && now >= new Date(`${request.date}T${request.time || "00:00"}`).getTime() - 15 * 60 * 1000 && now <= new Date(`${request.date}T${request.time || "00:00"}`).getTime() + 60 * 60 * 1000);
    const room = document.getElementById("session-room"); if (room) room.hidden = !roomRequest;
    if (roomRefreshTimer) window.clearTimeout(roomRefreshTimer);
    const nowForRoom = Date.now();
    const nextRoomBoundary = requests.filter(request => request.status === "confirmed" && request.type === "Online").flatMap(request => {
      const start = new Date(`${request.date}T${request.time || "00:00"}`).getTime(); return [start - 15 * 60 * 1000, start + 60 * 60 * 1000];
    }).filter(value => Number.isFinite(value) && value > nowForRoom).sort((a, b) => a - b)[0];
    if (nextRoomBoundary) roomRefreshTimer = window.setTimeout(renderRequests, Math.max(50, nextRoomBoundary - nowForRoom + 20));
    renderAcceptedChats();
    renderUpcoming();
  }
  document.getElementById("join-session-room")?.addEventListener("click", () => { document.getElementById("join-session-room").hidden = true; document.getElementById("leave-session-room").hidden = false; document.getElementById("session-room-status").textContent = "Joined local room demonstration; no media is transmitted."; });
  document.getElementById("leave-session-room")?.addEventListener("click", () => { document.getElementById("leave-session-room").hidden = true; document.getElementById("join-session-room").hidden = false; document.getElementById("session-room-status").textContent = "Left room; appointment remains confirmed."; });

  renderRequests();
  // Handle the individual session request form.
  bookingForm.addEventListener("submit", function (event) {
    if (bookingForm.dataset.submissionDisabled === "true") { event.preventDefault(); return; }
    event.preventDefault();

    if (!bookingForm.checkValidity()) {
      bookingForm.reportValidity();
      return;
    }

    if (sessionDate.value < getLocalDateString()) {
      showMessage(
        bookingMessage,
        "Please select today or a future date.",
        true
      );
      return;
    }

    let subscription = null;
    try { const accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); subscription = accounts[String(activeDemoAccount?.email || "").toLowerCase()]?.subscription; } catch (_) {}
    if (!personalState?.hasPaidMembership(subscription)) { showMessage(bookingMessage, "A paid membership with remaining access is required for individual booking. Trial access is for self-support only.", true); return; }

    const selectedProfile = [...document.querySelectorAll(".therapist-card")].find(card => card.dataset.therapist === therapistSelect.value);
    if (!selectedProfile) { showMessage(bookingMessage, "Select a currently approved, active directory listing before requesting a session.", true); return; }
    const request = {
      id: nextRequestId++,
      therapist: therapistSelect.value,
      therapistEmail: selectedProfile.dataset.therapistEmail || "",
      date: sessionDate.value,
      time: sessionTime.value,
      type: sessionType.value,
      kind: bookingKind.value,
      note: sessionNote.value.trim(),
      samplePrice: selectedProfile?.dataset.price || "Sample price not provided",
      samplePriceIsDemo: selectedProfile?.classList.contains("fictional-profile") || false,
      status: "pending-therapist-approval",
      therapistSnapshot: { name: therapistSelect.value, specialty: selectedProfile.dataset.specialtyLabel || "", price: selectedProfile.dataset.price === "" ? null : selectedProfile.dataset.price, clinicAddress: selectedProfile.dataset.clinicAddress || null, formats: selectedProfile.dataset.formats || "", durationMinutes: selectedProfile.dataset.duration || null },
      refundStatus: "not-applicable"
    };

    if (!validatePersonalSlot(request).ok) { showMessage(bookingMessage, "That time is unavailable or overlaps another Personal, Family, or Group appointment.", true); return; }

    if (request.type === "In person" && !request.therapistSnapshot.clinicAddress) { showMessage(bookingMessage, "This listing does not provide a clinic address, so in-person booking is unavailable.", true); return; }

    requests.push(request);
    if (!persistRequests()) {
      requests.pop();
      showMessage(bookingMessage, "Could not save this demo request in this browser. Check available storage and try again.", true);
      return;
    }
    renderRequests();

    showMessage(
      bookingMessage,
      "Your request is displayed for this demo only. It has not been sent to a therapist."
    );

    bookingForm.reset();
    bookingKind.value = "consultation";
    document.getElementById("booking-heading").textContent = t("Request Initial Consultation");
    noteCount.textContent = "0";
    sessionDate.min = getLocalDateString();
  });

  // Character count only; this private writing is not scanned for risk keywords.
  reflectionEntry.addEventListener("input", function () {
    reflectionCount.textContent = reflectionEntry.value.length;
  });

  // Finish the reflection without saving it or sending it to a server.
  document.getElementById("save-venting").addEventListener("click", function () {
    if (!reflectionEntry.value.trim()) {
      showMessage(
        reflectionMessage,
        "Write something in your reflection before finishing.",
        true
      );

      reflectionEntry.focus();
      return;
    }

    showMessage(
      reflectionMessage,
      "Reflection completed for this visit. Your writing stays on this page only and will be cleared when you leave or refresh."
    );
  });

  // Search and specialty filter for the fictional sample profiles and any existing demo listings.
  const directorySearch = document.getElementById("therapist-search");
  const specialtyFilter = document.getElementById("therapist-specialty");
  function filterDirectory() {
    const query = (directorySearch?.value || "").trim().toLowerCase();
    const specialty = specialtyFilter?.value || "";
    const specialtyTerms = {
      stress: ["stress", "anxiety"],
      relationships: ["relationship"],
      wellbeing: ["wellbeing", "emotional", "development"]
    }[specialty] || [];
    const cards = [...document.querySelectorAll("#find-tab .therapist-card")];
    cards.forEach(card => {
      const content = (card.dataset.search || card.textContent || "").toLowerCase();
      const matchesQuery = !query || content.includes(query);
      const specialties = (card.dataset.specialty || content).toLowerCase();
      const matchesSpecialty = !specialty || specialtyTerms.some(term => specialties.includes(term));
      card.hidden = !(matchesQuery && matchesSpecialty);
    });
    const noResults = document.getElementById("directory-no-results");
    if (noResults) noResults.hidden = cards.filter(card => !card.hidden && !card.parentElement.hidden).length > 0;
  }
  directorySearch?.addEventListener("input", filterDirectory);
  specialtyFilter?.addEventListener("change", filterDirectory);
  window.addEventListener("nafas:languagechange", filterDirectory);

  // Browser-only shared demo messaging, limited to an assigned therapist or accepted consultation.
  const chatSelect = document.getElementById("chat-therapist-select");
  const chatForm = document.getElementById("therapist-chat-form");
  const chatInput = document.getElementById("therapist-chat-input");
  const chatTranscript = document.getElementById("chat-transcript");
  const acceptedChatList = document.getElementById("accepted-chat-list");
  const chatPanel = document.getElementById("therapist-chat");
  function currentTherapistEmail(name){const option=[...(chatSelect?.options||[])].find(item=>item.value===name);if(option?.dataset.therapistEmail)return option.dataset.therapistEmail;const assignment=personalState?.read("assignedTherapist",null);if(assignment?.name===name)return assignment.email;return requests.find(row=>row.therapist===name&&row.therapistEmail)?.therapistEmail||"";}
  function conversationMessages(name){const email=currentTherapistEmail(name);if(!email)return[];try{const rows=JSON.parse(localStorage.getItem("nafas.therapistMessages.v1")||"[]");return(Array.isArray(rows)?rows:[]).filter(row=>row.personalEmail===String(activeDemoAccount?.email||"").toLowerCase()&&row.therapistEmail===email).sort((a,b)=>String(a.at).localeCompare(String(b.at)));}catch(_){return[];}}
  function acceptedTherapists() {
    const names = requests.filter(request => request.kind === "consultation" && ["Accepted", "approved-awaiting-payment", "confirmed"].includes(request.status)).map(request => request.therapist);
    if (assignedTherapistName) names.push(assignedTherapistName);
    return [...new Set(names)];
  }
  function renderAcceptedChats() {
    if (!chatSelect || !acceptedChatList) return;
    const previous = chatSelect.value;
    const names = acceptedTherapists();
    chatSelect.replaceChildren(new Option(t("Select an accepted request"), ""));
    acceptedChatList.replaceChildren();
    chatPanel.hidden = names.length === 0;
    if (!names.length) {
      const empty = document.createElement("p"); empty.className = "empty-state-copy";
      empty.textContent = t("No accepted consultation requests yet. Choose a therapist and request an initial consultation to start."); acceptedChatList.append(empty);
      chatTranscript.replaceChildren();
      const prompt = document.createElement("p"); prompt.className = "empty-state-copy"; prompt.textContent = t("Private demo chat becomes available after an accepted consultation."); chatTranscript.append(prompt);
      return;
    }
    names.forEach(name => {
      chatSelect.append(new Option(name, name));
      const card = document.createElement("article"); card.className = "accepted-chat-card";
      const title = document.createElement("h3"); title.textContent = name; title.dataset.i18nIgnore = "";
      const note = document.createElement("p"); note.textContent = name === assignedTherapistName ? t("Assigned therapist · demo access") : t("Accepted consultation · demo access");
      const open = document.createElement("button"); open.type = "button"; open.className = "primary-button"; open.dataset.openDemoChat = name; open.textContent = t("Open demo chat");
      const video = document.createElement("button"); video.type = "button"; video.className = "outline-button"; video.dataset.requestVideo = name; video.textContent = t("Request Video Session");
      card.append(title, note, open, video); acceptedChatList.append(card);
    });
    chatSelect.value = names.includes(previous) ? previous : "";
    renderChat();
  }
  function renderChat() {
    const name = chatSelect?.value;
    chatTranscript.replaceChildren();
    if (!name) {
      const p = document.createElement("p"); p.className = "empty-state-copy";
      p.textContent = t("Select an accepted consultation to open its separate demo conversation."); chatTranscript.append(p); return;
    }
    const messages = conversationMessages(name);
    if (!messages.length) {
      const p = document.createElement("p"); p.className = "empty-state-copy"; p.textContent = t("No demo messages in this conversation yet."); chatTranscript.append(p);
    }
    messages.forEach(message => {
      const row = document.createElement("article"); row.className = `chat-demo-message${message.from === "personal-user" ? " from-user" : ""}`;
      const who = document.createElement("strong"); who.textContent = message.from === "personal-user" ? t("You · demo") : `${name} · ${t("therapist message · demo")}`;
      const body = document.createElement("p"); body.textContent = message.text; body.dataset.i18nIgnore = "";
      const date=new Date(message.at);const time = document.createElement("time"); time.dateTime = date.toISOString(); time.textContent = date.toLocaleTimeString(activeLocale(), { hour: "numeric", minute: "2-digit" });
      row.append(who, body, time); chatTranscript.append(row);
    });
    chatTranscript.scrollTop = chatTranscript.scrollHeight;const therapistEmail=currentTherapistEmail(name);if(therapistEmail&&messages.some(message=>message.from==="therapist"&&!message.read)){try{const rows=JSON.parse(localStorage.getItem("nafas.therapistMessages.v1")||"[]");localStorage.setItem("nafas.therapistMessages.v1",JSON.stringify((Array.isArray(rows)?rows:[]).map(row=>row.therapistEmail===therapistEmail&&row.personalEmail===String(activeDemoAccount?.email||"").toLowerCase()&&row.from==="therapist"?{...row,read:true}:row)));}catch(_){}}
  }
  chatSelect?.addEventListener("change", renderChat);
  document.addEventListener("click", event => {
    const chatButton = event.target.closest("[data-open-demo-chat]");
    if (chatButton) {
      openTab("chats-tab"); chatSelect.value = chatButton.dataset.openDemoChat; renderChat(); chatInput.focus(); return;
    }
    const videoButton = event.target.closest("[data-request-video]");
    if (videoButton) { prepareBooking(videoButton.dataset.requestVideo, "video"); return; }
  });
  chatForm?.addEventListener("submit", event => {
    event.preventDefault();
    if (!chatSelect.value || !acceptedTherapists().includes(chatSelect.value) || !chatInput.value.trim()) return;
    const name = chatSelect.value,email=currentTherapistEmail(name);if(!email)return;let rows=[];try{rows=JSON.parse(localStorage.getItem("nafas.therapistMessages.v1")||"[]");}catch(_){}if(!Array.isArray(rows))rows=[];rows.push({id:"msg-"+Date.now().toString(36),personalEmail:String(activeDemoAccount?.email||"").toLowerCase(),therapistEmail:email,conversationId:String(activeDemoAccount?.email||"").toLowerCase()+"|"+email,from:"personal-user",text:chatInput.value.trim(),at:new Date().toISOString(),read:false,demo:true});try{localStorage.setItem("nafas.therapistMessages.v1",JSON.stringify(rows));const key="nafas.therapistNotifications.v1:"+email,list=JSON.parse(localStorage.getItem(key)||"[]");localStorage.setItem(key,JSON.stringify([...(Array.isArray(list)?list:[]),{id:"chat-"+Date.now().toString(36),type:"message",message:"New demo message from a Personal User.",createdAt:new Date().toISOString(),read:false}].slice(-100)));}catch(_){return;}chatInput.value = ""; renderChat();
  });
  window.addEventListener("storage",event=>{if(event.key==="nafas.therapistMessages.v1")renderChat();});
  window.addEventListener("nafas:languagechange", () => {
    renderAssignedTherapist();
    document.getElementById("booking-heading").textContent = t(bookingKind.value === "video" ? "Request Video Session" : "Request Initial Consultation");
    renderRequests();
    renderAcceptedChats();
    if (profileDialog.open && currentProfileCard) openProfile(currentProfileCard);
  });
});
