"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const key = "nafas.frontendDemoAccounts.v1";
  const organicRoot = document.getElementById("approved-therapist-listings");
  const sponsoredRoot = document.getElementById("sponsored-therapist-listings");
  const select = document.getElementById("therapist-select");
  if (!organicRoot || !sponsoredRoot) return;
  let accounts = {};
  try { accounts = JSON.parse(localStorage.getItem(key) || "{}"); } catch (error) {}
  if (!accounts || typeof accounts !== "object" || Array.isArray(accounts)) accounts = {};
  // Seed isolated fictional provider records only when absent; never mutate existing user/provider records.
  const demos = [
    ["layla.haddad.demo@nafas.local", "Layla Haddad", "Stress and anxiety", "Fictional demo profile; no real qualification claimed", "6 years (fictional example)", 25, "Online", "Arabic, English", "Supports people exploring stress and anxiety. Fictional demonstration profile.", "Mon–Thu, 10:00–16:00"],
    ["sami.khalil.demo@nafas.local", "Sami Khalil", "Relationships", "Fictional demo profile; no real qualification claimed", "8 years (fictional example)", 30, "Online, In person", "Arabic, English", "Supports reflection on relationships and communication. Fictional demonstration profile.", "Sun–Wed, 12:00–18:00"],
    ["mira.nasser.demo@nafas.local", "Mira Nasser", "Emotional wellbeing", "Fictional demo profile; no real qualification claimed", "5 years (fictional example)", 20, "Online", "Arabic", "Supports emotional awareness and personal development. Fictional demonstration profile.", "Mon–Fri, 09:00–14:00"],
    ["omar.saleh.demo@nafas.local", "Omar Saleh", "Stress and anxiety", "Fictional demo profile; no real qualification claimed", "7 years (fictional example)", 35, "Online, In person", "Arabic, English", "Supports coping with life changes and everyday pressure. Fictional demonstration profile.", "Sun–Thu, 14:00–20:00"]
  ];
  let seeded = false;
  demos.forEach(([email, name, specialty, qualifications, experience, price, formats, languages, bio, availability], index) => {
    if (accounts[email]) return;
    accounts[email] = { role: "therapist", name, demo: true, therapistIndividualPriceApproval: { status: "approved", amountJod: price, currency: "JOD", approvedAt: "2026-01-01T00:00:00.000Z", demo: true }, therapistApplication: { status: "approved", demo: true, details: { name, title: "Fictional demo facilitator", specialty, qualifications, experience, priceJod: price, samplePrice: `${price.toFixed(2)} JOD`, formats, languages, bio, availability, durationMinutes: 50, clinicAddress: formats.includes("In person") ? "Demo Clinic, Amman (fictional)" : "" } }, therapistDirectoryListing: { enabled: true, demo: true } };
    seeded = true;
  });
  let taggedDemoPrice = false;
  demos.forEach(([email, , , , , price]) => { const account = accounts[email]; if (account?.demo && !account.therapistIndividualPriceApproval) { account.therapistIndividualPriceApproval = { status: "approved", amountJod: price, currency: "JOD", approvedAt: "2026-01-01T00:00:00.000Z", demo: true }; taggedDemoPrice = true; } });
  if (seeded || taggedDemoPrice) { try { localStorage.setItem(key, JSON.stringify(accounts)); } catch (_) {} }
  // Group rows pass the page's published + Admin + facilitator approval checks and reuse approved demo providers.
  let groups = [];
  try { groups = JSON.parse(localStorage.getItem("nafas.publishedGroupSessions.v1") || "[]"); } catch (_) {}
  if (!Array.isArray(groups)) groups = [];
  const groupSeed = [
    ["demo-group-anxiety", "Managing Anxiety", "A supportive discussion about common anxiety patterns and practical coping approaches.", "layla.haddad.demo@nafas.local", 8, 60],
    ["demo-group-depression", "Understanding Depression", "A respectful space to understand low mood, daily challenges, and ways to seek support.", "mira.nasser.demo@nafas.local", 8, 60],
    ["demo-group-confidence", "Building Self-Confidence", "Explore self-talk, personal strengths, and small steps toward confidence.", "sami.khalil.demo@nafas.local", 8, 75],
    ["demo-group-emotional-support", "General Emotional Support", "An open, facilitated space to share everyday feelings and feel heard.", "omar.saleh.demo@nafas.local", 8, 60]
  ];
  let changedGroups = false;
  groupSeed.forEach(([id, title, description, therapistEmail, capacity, durationMinutes], index) => {
    if (groups.some(row => row?.id === id)) return;
    const startsAt = new Date(Date.now() + (index + 3) * 86400000); startsAt.setHours(17, 0, 0, 0);
    const provider = accounts[therapistEmail];
    groups.push({ id, title, description, therapistEmail, therapistName: provider.name, status: "published", adminApproved: true, therapistApproved: true, startsAt: startsAt.toISOString(), capacity, durationMinutes, type: "topic-discussion", samplePrice: "5.00 JOD", demo: true });
    changedGroups = true;
  });
  if (changedGroups) { try { localStorage.setItem("nafas.publishedGroupSessions.v1", JSON.stringify(groups)); } catch (_) {} }
  const approved = Object.entries(accounts).filter(([, account]) => account && account.role === "therapist" && account.therapistApplication?.status === "approved" && account.therapistDirectoryListing?.enabled === true && account.therapistIndividualPriceApproval?.status === "approved" && Number.isFinite(Number(account.therapistIndividualPriceApproval.amountJod)) && Number(account.therapistIndividualPriceApproval.amountJod) >= 0).map(([email, account]) => {
    let preview = account.therapistProfile || {};
    try { preview = { ...preview, ...JSON.parse(sessionStorage.getItem("nafas.therapistProfilePreview.v1:" + email) || "{}") }; } catch (_) {}
    const supplied = account.therapistApplication.details || {};
    const price = Number(account.therapistIndividualPriceApproval.amountJod);
    const details = { ...supplied, ...preview, name: preview.displayName || supplied.name || account.name, specialty: supplied.specialty, qualifications: supplied.qualifications, experience: supplied.experience, priceJod: price, samplePrice: `${price.toFixed(2)} JOD`, availability: preview.availability || supplied.availability };
    return { email, account, details, promotion: account.therapistPromotion || {} };
  });
  const now = Date.now();
  const sponsored = approved.filter(item => item.promotion.status === "active" && item.promotion.expiresAt && new Date(item.promotion.expiresAt).getTime() > now);
  const sponsoredEmails = new Set(sponsored.map(item => item.email));
  const organic = approved.filter(item => !sponsoredEmails.has(item.email));
  function text(tag, className, value) { const node = document.createElement(tag); if (className) node.className = className; node.textContent = value; return node; }
  function localized(value) { return window.NafasPersonalI18n?.t(value) || value; }
  function empty(root, copy) { root.replaceChildren(text("p", "listing-empty", copy)); }
  function showListingGroup(root, visible) { root.hidden = !visible; if (root.previousElementSibling?.classList.contains("section-header")) root.previousElementSibling.hidden = !visible; }
  function addOption(name, email) {
    if (!name) return;
    if (select && ![...select.options].some(option => option.value === name)) {
      const option = document.createElement("option"); option.value = name; option.textContent = name; option.dataset.i18nIgnore = ""; select.append(option);
      option.dataset.therapistEmail=email||"";
    }
    const chatSelect = document.getElementById("chat-therapist-select");
    if (chatSelect && ![...chatSelect.options].some(item => item.value === name)) {
      const chatOption = document.createElement("option"); chatOption.value = name; chatOption.textContent = name; chatOption.dataset.i18nIgnore = "";chatOption.dataset.therapistEmail=email||""; chatSelect.append(chatOption);
    }
  }
  function renderCard(item, isSponsored) {
    const details = item.details;
    const name = String(details.name || item.account.name || "Approved therapist").slice(0, 100);
    const title = String(details.title || "Therapist").slice(0, 100);
    const specialty = String(details.specialty || "Specialization not provided").slice(0, 120);
    const card = document.createElement("article"); card.className = `therapist-card directory-provider-card${item.account.demo ? " fictional-profile" : ""}`;
    card.dataset.specialty = String(details.specialty || "").toLowerCase();
    card.dataset.search = `${name} ${title} ${specialty}`.toLowerCase();
    card.dataset.therapist = name;
    card.dataset.therapistEmail = item.email;
    card.dataset.specialtyLabel = specialty;
    card.dataset.qualification = String(details.qualifications || details.qualification || "").slice(0, 300);
    card.dataset.certificates = String(details.certificates || "").slice(0, 400);
    card.dataset.credentials = "Provider-supplied listing details; credential verification is not established by this demo.";
    card.dataset.experience = String(details.experience || "").slice(0, 160);
    card.dataset.bio = String(details.bio || details.profile || "").slice(0, 500);
    card.dataset.price = String(details.samplePrice ?? "").slice(0, 80);
    card.dataset.clinicAddress = String(details.clinicAddress || details.address || "").slice(0, 240);
    card.dataset.availableTimes = Array.isArray(details.availableTimes) ? details.availableTimes.join(", ").slice(0, 500) : "";
    card.dataset.formats = Array.isArray(details.formats) ? details.formats.join(", ").slice(0, 120) : "";
    if (!card.dataset.formats && typeof details.formats === "string") card.dataset.formats = details.formats.slice(0, 120);
    card.dataset.languages = String(details.languages || "").slice(0, 160);
    card.dataset.duration = String(details.durationMinutes || "").slice(0, 20);
    card.dataset.availability = Array.isArray(details.availability) ? details.availability.join(", ").slice(0, 160) : String(details.availability || "").slice(0, 160);
    const badge = text("span", item.account.demo ? "profile-verification fictional-badge" : (isSponsored ? "placement-label sponsored-label" : "placement-label organic-label"), item.account.demo ? "Fictional demo profile · Not verified" : (isSponsored ? "Sponsored placement · Not credential verification" : "Provider listing · Verification status unknown"));
    const initials = text("div", "therapist-initials", name.split(/\s+/).slice(0, 2).map(part => part[0]).join("").toUpperCase());
    const content = document.createElement("div"); content.className = "therapist-content";
    content.append(text("h3", "", name), text("p", "therapist-role", title), text("p", "therapist-bio", specialty));
    const qualification = card.dataset.qualification || localized("Qualification details not provided in this demo listing.");
    const experience = card.dataset.experience || localized("Experience details not provided in this demo listing.");
    content.append(text("p", "profile-fact", `${qualification} · ${experience}`));
    const suppliedFacts = [card.dataset.languages && `${localized("Languages")}: ${card.dataset.languages}`, card.dataset.formats && `${localized("Formats")}: ${card.dataset.formats}`, card.dataset.availability && `${localized("Availability preview")}: ${card.dataset.availability}`, card.dataset.duration && `${localized("Session duration")}: ${card.dataset.duration} min`, card.dataset.price && `${localized("Sample price")}: ${card.dataset.price} JOD`].filter(Boolean);
    if (card.dataset.certificates) suppliedFacts.push(`${localized("Certificates")}: ${card.dataset.certificates}`);
    if (suppliedFacts.length) { const facts = text("p", "profile-fact", suppliedFacts.join(" · ")); facts.dataset.i18nIgnore = ""; content.append(facts); }
    const profile = text("button", "text-button view-therapist-profile", "View Profile"); profile.type = "button";
    if (isSponsored) content.append(text("p", "sponsored-disclosure", "Paid visibility placement; this label does not indicate clinical quality or ranking."));
    const request = text("button", "outline-button listing-request-button", "Book Session"); request.type = "button"; request.dataset.therapist = name;
    const publishedReviews = (() => { try { const rows = JSON.parse(localStorage.getItem("nafas.therapistReviews.v1") || "[]"); return Array.isArray(rows) ? rows.filter(review => review.therapistEmail === item.email && review.visibility === "published") : []; } catch (_) { return []; } })();
    if (publishedReviews.length) { const average = publishedReviews.reduce((sum, review) => sum + Number(review.rating || 0), 0) / publishedReviews.length; content.append(text("p", "profile-fact", `${average.toFixed(1)}/5 · ${publishedReviews.length} published review(s)`)); }
    content.append(profile, request); card.append(badge, initials, content); addOption(name,item.email); return card;
  }
  sponsoredRoot.replaceChildren(); organicRoot.replaceChildren();
  if (sponsored.length) sponsored.forEach(item => sponsoredRoot.append(renderCard(item, true)));
  else empty(sponsoredRoot, "No active Sponsored listings. Promotion is separate from Admin approval and is not a quality ranking.");
  showListingGroup(sponsoredRoot, sponsored.length > 0);
  if (organic.length) organic.forEach(item => organicRoot.append(renderCard(item, false)));
  else empty(organicRoot, "No approved organic therapist listings are currently available.");
  showListingGroup(organicRoot, organic.length > 0);
});
