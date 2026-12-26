"use strict";
document.documentElement.dataset.familyPage = "support-guidance";
document.addEventListener("DOMContentLoaded", () => {
  const page = document.querySelector(".fg-page");
  if (!page) return;
  const $ = id => document.getElementById(id);
  const labels = {
    family:["Family guidance","إرشاد العائلة"],
    hero:["Support with empathy and understanding.","ادعم من تحب بتفهّم وتعاطف."],
    heroDescription:["Explore practical, respectful ways to support someone you care about while protecting their privacy and your own wellbeing.","اكتشف طرقًا عملية ومحترمة لدعم من تحب مع حماية خصوصيته وراحتك النفسية."],
    heroImage:["A calm conversation between two family members","حوار هادئ بين فردين من العائلة"],
    explore:["Explore guidance","استكشف الإرشادات"], quick:["Practical support","دعم عملي"],
    topics:["Explore guidance topics","استكشف موضوعات الإرشاد"],
    topicsDescription:["Choose a topic to see a related educational suggestion.","اختر موضوعًا لعرض اقتراح تعليمي مرتبط به."],
    workspace:["Guidance workspace","مساحة الإرشاد"], workspaceTitle:["Nafas Family Guidance","إرشاد عائلة نفَس"],
    unavailable:["AI generation unavailable","التوليد بالذكاء الاصطناعي غير متاح"],
    statusNote:["Explore predefined educational suggestions. No AI service is connected and no conversation is monitored.","استكشف اقتراحات تعليمية معدّة مسبقًا. لا توجد خدمة ذكاء اصطناعي متصلة ولا تتم مراقبة المحادثات."],
    questions:["Suggested questions","أسئلة مقترحة"], new:["New conversation","محادثة جديدة"], delete:["Delete conversation","حذف المحادثة"],
    empty:["How can we help you support someone today?","كيف يمكننا مساعدتك في دعم شخص اليوم؟"],
    emptyNote:["Choose a question or explore a topic to begin.","اختر سؤالًا أو استكشف موضوعًا للبدء."],
    yourQuestion:["Your question","سؤالك"], placeholder:["Ask for a general supportive idea…","اطلب فكرة عامة للدعم…"], send:["Show guidance","اعرض الإرشاد"],
    privacyHint:["Use general questions only. Do not include names or private records. Suggestions are predefined, not clinical advice.","استخدم أسئلة عامة فقط. لا تذكر أسماء أو سجلات خاصة. الاقتراحات معدّة مسبقًا وليست نصائح سريرية."],
    you:["You","أنت"], suggestion:["Educational suggestion","اقتراح تعليمي"], history:["Previous conversations","المحادثات السابقة"],
    confirmDelete:["Delete this conversation?","هل تريد حذف هذه المحادثة؟"],
    education:["Learning library","مكتبة التعلّم"], library:["Practical guidance","إرشادات عملية"], filterLabel:["Filter guidance resources","تصفية موارد الإرشاد"],
    all:["All topics","كل الموضوعات"], wellbeing:["Emotional wellbeing","العافية العاطفية"], communication:["Communication","التواصل"], daily:["Daily support","الدعم اليومي"], caregiver:["Supporter wellbeing","عافية الداعم"],
    educationNote:["General educational information only. It does not replace advice from a qualified professional.","معلومات تعليمية عامة فقط. لا تغني عن مشورة مختص مؤهل."],
    guided:["Guided prompt · not AI","اقتراح موجّه · دون ذكاء اصطناعي"], promptTitle:["Choose a conversation prompt","اختر اقتراحًا للحوار"],
    promptLabel:["What would you like help with?","بماذا تريد المساعدة؟"], choose:["Choose a topic","اختر موضوعًا"], show:["Show suggestion","اعرض الاقتراح"],
    next:["Continue exploring","تابع الاستكشاف"], related:["Related support","دعم ذو صلة"],
    safety:["If someone may be in immediate danger, contact local emergency services or go to the nearest emergency department. Nafas Family Guidance cannot monitor or contact help.","إذا كان شخص في خطر فوري، فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ. لا يستطيع إرشاد العائلة مراقبة الخطر أو الاتصال لطلب المساعدة."]
  };
  if (page.dataset.serverAi === "true") {
    labels.unavailable = ["Reviewed educational guidance", "إرشادات تعليمية معدّة مسبقًا"];
    labels.statusNote = ["These suggestions are predefined. Local AI guidance is available in the section above.", "هذه الاقتراحات معدّة مسبقًا. يتوفر الإرشاد المحلي بالذكاء الاصطناعي في القسم أعلاه."];
  }
  const topics = [
    {icon:"chat",title:["Communication & active listening","التواصل والاستماع الفعّال"],desc:["Listen with curiosity and give them room to speak.","استمع باهتمام وأفسح لهم المجال للكلام."],q:["How can I listen without judging?","كيف أستمع دون إصدار أحكام؟"],answer:["Try an open question such as, ‘Would you like to tell me more?’ Give them time, reflect what you heard, and ask whether they want listening or help thinking through options. Avoid comparisons, assumptions, and quick fixes.","جرّب سؤالًا مفتوحًا مثل «هل تود أن تخبرني بالمزيد؟». امنحهم الوقت، واعكس ما سمعته، واسأل إن كانوا يريدون الاستماع فقط أو التفكير في الخيارات. تجنب المقارنات والافتراضات والحلول المتسرعة."]},
    {icon:"heart",title:["Emotional support","الدعم العاطفي"],desc:["Acknowledge feelings and offer a small, practical choice.","اعترف بالمشاعر واقترح مساعدة عملية بسيطة."],q:["How can I support someone who feels overwhelmed?","كيف أدعم شخصًا يشعر بالإرهاق؟"],answer:["Start by listening and acknowledging that things feel difficult. Ask what would help most right now: quiet company, help with one practical task, or space. Offer a small choice and respect their answer. If distress continues, encourage support from a qualified professional.","ابدأ بالاستماع والاعتراف بصعوبة ما يمرون به. اسأل عمّا يساعد الآن مثل الرفقة الهادئة أو مهمة عملية واحدة أو بعض المساحة. اقترح خيارًا بسيطًا واحترم الإجابة. إذا استمر الضيق، شجّع على دعم مختص مؤهل."]},
    {icon:"sun",title:["Understanding difficult emotions","فهم المشاعر الصعبة"],desc:["Notice changes with care, without labels or assumptions.","لاحظ التغيرات باهتمام دون تصنيف أو افتراضات."],q:["How can I respond to difficult emotions?","كيف أستجيب للمشاعر الصعبة؟"],answer:["People respond to stress differently. Ask what they have noticed and what support they want. You might say, ‘That sounds like a lot to manage.’ Let them decide how much to share; do not try to diagnose them.","يستجيب الناس للضغط بطرق مختلفة. اسأل عمّا لاحظوه ونوع الدعم الذي يريدونه. يمكنك القول «يبدو أن ما تمر به صعب». دعهم يختارون ما يشاركونه، وتجنب محاولة تشخيصهم."]},
    {icon:"shield",title:["Healthy boundaries","الحدود الصحية"],desc:["Respect privacy, choice, and realistic limits.","احترم الخصوصية والاختيار والحدود الواقعية."],q:["How can I respect someone's boundaries?","كيف أحترم حدود شخص آخر؟"],answer:["Ask what they are comfortable sharing and respect their answer. You can offer support without requesting access to private journals or conversations. Choose support you can offer sustainably and set clear limits on your time.","اسأل عمّا يرتاحون لمشاركته واحترم إجابتهم. يمكنك تقديم الدعم دون طلب الوصول إلى اليوميات أو المحادثات الخاصة. اختر دعمًا تستطيع الاستمرار فيه وحدّد وقتك بوضوح."]},
    {icon:"person",title:["Encouraging professional support","تشجيع الدعم المهني"],desc:["Offer help finding qualified support while leaving the choice to them.","اعرض المساعدة في إيجاد مختص مع ترك القرار لهم."],q:["How can I encourage someone to seek professional support?","كيف أشجع شخصًا على طلب دعم مهني؟"],answer:["You could say, ‘You deserve support, and I can help you look at options if you want.’ Ask permission before offering suggestions, let them choose a qualified provider, and offer practical help such as accompanying them. Their decision and privacy remain theirs.","يمكنك القول «تستحق الدعم، ويمكنني مساعدتك في البحث عن خيارات إن رغبت». استأذن قبل تقديم الاقتراحات، واترك لهم اختيار مختص مؤهل، واعرض مساعدة عملية مثل مرافقتهم. قرارهم وخصوصيتهم لهم."]},
    {icon:"leaf",title:["Self-care for family supporters","العناية بالنفس لمن يقدم الدعم"],desc:["Make room for rest, relationships, and your own support.","أفسح مجالًا للراحة والعلاقات والدعم الشخصي."],q:["How can I take care of myself while supporting someone?","كيف أعتني بنفسي وأنا أدعم شخصًا؟"],answer:["Choose support you can offer sustainably, set clear limits on your time, and keep space for rest and your own relationships. Consider talking with someone you trust or a qualified professional for support for yourself too.","اختر دعمًا يمكنك الاستمرار فيه، وحدّد حدود وقتك، واترك مساحة للراحة وعلاقاتك. فكّر في التحدث مع شخص تثق به أو مختص مؤهل للحصول على دعم لنفسك أيضًا."]}
  ];
  const crisis = ["If someone may be in immediate danger or cannot stay safe, contact local emergency services now or go to the nearest emergency department. If safe, stay nearby and involve a trusted person. This guidance cannot reliably assess risk, monitor anyone, or contact help.","إذا كان شخص في خطر فوري أو لا يستطيع البقاء آمنًا، فاتصل بخدمات الطوارئ المحلية الآن أو توجّه إلى أقرب قسم طوارئ. إن كان ذلك آمنًا، ابقَ قريبًا واستعن بشخص موثوق. لا تستطيع هذه الإرشادات تقييم الخطر بشكل موثوق أو مراقبة أحد أو الاتصال بالمساعدة."];
  const fallback = ["You might begin with a calm, open question and ask what kind of support would feel useful. Offer one specific option, respect their boundaries, and avoid trying to diagnose or solve everything at once. A qualified mental health professional can help with ongoing concerns.","يمكنك البدء بسؤال هادئ ومفتوح عن نوع الدعم المفيد. اقترح خيارًا محددًا واحترم الحدود وتجنب محاولة التشخيص أو حل كل شيء دفعة واحدة. يستطيع مختص مؤهل بالصحة النفسية المساعدة في المخاوف المستمرة."];
  const depression = ["Ask how they have been feeling and listen without trying to diagnose. Offer a small practical choice, keep checking in with their permission, and encourage support from a qualified professional if they are open to it.","اسألهم عن شعورهم واستمع دون محاولة التشخيص. اعرض خيارًا عمليًا بسيطًا واطمئن عليهم بإذنهم، وشجّع دعم مختص مؤهل إذا كانوا مستعدين لذلك."];
  const library = [
    {category:"wellbeing",title:["Notice without diagnosing","لاحظ دون تشخيص"],desc:topics[2].desc,detail:["“What has felt hardest lately?” “What helps you feel a little more supported?” Let them decide how much to share.","«ما أصعب ما مررت به مؤخرًا؟» «ما الذي يساعدك على الشعور بالدعم؟» دعهم يقررون مقدار ما يشاركونه."]},
    {category:"communication",title:["Acknowledge their feelings","اعترف بمشاعرهم"],desc:["Reflect what you hear without comparing, dismissing, or immediately trying to fix the feeling.","اعكس ما تسمعه دون مقارنة المشاعر أو التقليل منها أو محاولة إصلاحها فورًا."],detail:["“That sounds like a lot to manage.” “Thank you for telling me.” “I may not know exactly how it feels, but I want to understand.”","«يبدو أن هذا صعب عليك». «شكرًا لإخباري». «قد لا أعرف تمامًا شعورك، لكنني أريد أن أفهم»."]},
    {category:"daily",title:["Offer specific, small help","اعرض مساعدة صغيرة ومحددة"],desc:["Everyday tasks can feel more manageable when support is practical and offered with permission.","قد تصبح المهام اليومية أسهل عندما تكون المساعدة عملية وتُقدّم بإذن."],detail:["Ask whether help with a meal, a ride, an errand, or company would be useful. Accept “no” and ask again another time if appropriate.","اسأل إن كانت المساعدة في وجبة أو مشوار أو رفقة مفيدة. تقبّل الرفض واسأل في وقت آخر إن كان مناسبًا."]},
    {category:"caregiver",title:["Keep supportive boundaries","حافظ على حدود داعمة"],desc:["Choose realistic ways to help and make time for your own rest, relationships, and support.","اختر طرقًا واقعية للمساعدة وخصص وقتًا لراحتك وعلاقاتك ودعمك."],detail:["Decide when you are available, identify someone you can talk with, and seek your own professional support if the situation is weighing on you.","حدّد أوقات توافرك وشخصًا يمكنك التحدث معه، واطلب دعمًا مهنيًا لنفسك إذا أثقل عليك الوضع."]}
  ];
  const related = [
    ["/Family/Academy","book",["Mental Health Academy","أكاديمية الصحة النفسية"],["Educational learning paths","مسارات تعليمية"]],
    ["/Family/PracticeConversations","chat",["Practice Conversations","تدريب المحادثات"],["Practice supportive language","تدرّب على لغة داعمة"]],
    ["/Family/HelpSafety","shield",["Safety & Crisis Guidance","إرشادات السلامة والأزمات"],["Urgent support information","معلومات الدعم العاجل"]],
    ["/Family/Consultations","person",["Family Consultations","الاستشارات العائلية"],["Professional consultation options","خيارات الاستشارات المهنية"]]
  ];
  const prompts = [
    [["Starting a supportive conversation","بدء حوار داعم"],["Try an open question such as, ‘What has been weighing on you lately?’ Then give them time to answer without rushing to fix it.","جرّب سؤالًا مفتوحًا مثل «ما الذي يثقل عليك مؤخرًا؟» ثم امنحهم الوقت للإجابة دون استعجال الحل."]],
    [["Offering practical help","عرض مساعدة عملية"],["Offer one specific choice. ‘Would help with a meal, a ride, or company be useful this week?’ Let them choose or decline.","اعرض خيارًا محددًا مثل «هل تفيدك وجبة أو توصيلة أو رفقة هذا الأسبوع؟» ودعهم يختارون أو يرفضون."]],
    [topics[3].q,topics[3].answer]
  ];
  let language = "en", selected = -1, filter = "all", active = null, conversations = [];
  const account = window.NafasFamilyState?.activeAccount?.();
  const canStore = page.dataset.serverAi !== "true" && account?.role === "family" && account.email === (page.dataset.account || "").trim().toLowerCase();
  if (canStore) {
    const saved = window.NafasFamilyState.read("guidanceConversations", []);
    if (Array.isArray(saved)) conversations = saved.filter(c => c && Array.isArray(c.messages));
  }
  const tr = value => value[language === "ar" ? 1 : 0];
  const el = (tag, cls, value) => { const node = document.createElement(tag); if (cls) node.className = cls; if (value !== undefined) node.textContent = value; return node; };
  function icon(name) {
    const ns = "http://www.w3.org/2000/svg", svg = document.createElementNS(ns,"svg"), use = document.createElementNS(ns,"use");
    svg.setAttribute("class","fg-icon"); svg.setAttribute("aria-hidden","true"); use.setAttribute("href","#fg-"+name); svg.append(use); return svg;
  }
  function mark(name) { const node = el("span","fg-mark"); node.append(icon(name)); return node; }
  function persist() { if (canStore) window.NafasFamilyState.write("guidanceConversations",conversations); }
  function responseIndex(q) {
    if (/immediate danger|suicid|self[- ]?harm|hurt them|unsafe right now|انتحار|إيذاء النفس|اذاء النفس|خطر فوري/.test(q)) return -2;
    if (/depress|اكتئاب/.test(q)) return -3;
    if (/overwhelm|stress|anxious|ضغط|مرهق|قلق|إرهاق/.test(q)) return 1;
    if (/boundary|boundaries|privacy|حدود|خصوصية/.test(q)) return 3;
    if (/professional|therap|counsel|مختص|مهني|معالج/.test(q)) return 4;
    if (/myself|self[- ]?care|caregiver|rest|نفسي|راحتي|عناية/.test(q)) return 5;
    if (/listen|judg|talk|conversation|communicat|استمع|الاستماع|حوار|تواصل/.test(q)) return 0;
    return -1;
  }
  function add(question, index) {
    if (!question.trim()) return;
    if (!active) {
      active = {id:"fg-"+Date.now()+"-"+Math.random().toString(36).slice(2,8),createdAt:new Date().toISOString(),messages:[]};
      conversations.push(active);
    }
    active.messages.push({sender:"user",text:question.trim(),createdAt:new Date().toISOString()});
    active.messages.push({sender:"assistant",guidanceIndex:index,createdAt:new Date().toISOString()});
    active.updatedAt = new Date().toISOString();
    conversations = conversations.slice(-50); persist(); renderConversation();
  }
  function renderConversation() {
    const transcript = $("fg-transcript"), history = $("fg-history");
    transcript.replaceChildren(); history.replaceChildren();
    $("fg-delete").disabled = !active;
    if (!active?.messages?.length) {
      const empty = el("div","fg-empty"); empty.append(icon("chat"),el("p","",tr(labels.empty)),el("p","fg-hint",tr(labels.emptyNote))); transcript.append(empty);
    } else active.messages.forEach(message => {
      const user = message.sender === "user", box = el("div","fg-message"+(user?" user":""));
      const value = user ? String(message.text || "") : Number.isInteger(message.guidanceIndex) ? tr(message.guidanceIndex === -2 ? crisis : message.guidanceIndex === -3 ? depression : message.guidanceIndex === -1 ? fallback : topics[message.guidanceIndex]?.answer || fallback) : String(message.text || "");
      const p = el("p","",value); p.dir = "auto";
      box.append(el("small","",tr(user?labels.you:labels.suggestion)),p); transcript.append(box);
    });
    transcript.scrollTop = transcript.scrollHeight;
    const recommendation = $("fg-recommendation"), last = active?.messages?.at(-1)?.guidanceIndex;
    recommendation.replaceChildren(); recommendation.hidden = !Number.isInteger(last);
    if (Number.isInteger(last)) {
      const paths = {0:"communication",1:"emotional-support",2:"depression",3:"communication",4:"emotional-support",5:"self-care","-2":"crisis-awareness","-3":"depression","-1":"emotional-support"};
      const path = paths[last] || "emotional-support", link = el("a","",tr(["Open related Academy path","افتح المسار التعليمي المرتبط"]));
      link.href = "/Family/Academy?path="+encodeURIComponent(path); recommendation.append(link);
    }
    const others = conversations.filter(c=>c!==active);
    history.hidden = !others.length;
    if (others.length) {
      history.append(el("strong","",tr(labels.history)));
      others.slice().reverse().forEach(c=>{
        const title = c.messages.find(m=>m.sender==="user")?.text || tr(labels.history);
        const button = el("button","",String(title).slice(0,60)); button.type="button"; button.dir="auto";
        button.addEventListener("click",()=>{active=c;selected=-1;renderTopics();renderConversation();}); history.append(button);
      });
    }
  }
  function renderTopics() {
    $("fg-topics").replaceChildren();
    topics.forEach((topic,index)=>{
      const button = el("button","fg-topic"); button.type="button"; button.setAttribute("aria-pressed",String(index===selected));
      button.append(mark(topic.icon),el("h3","",tr(topic.title)),el("p","",tr(topic.desc)),el("span","fg-topic-action",tr(labels.explore)));
      button.addEventListener("click",()=>{selected=index;add(tr(topic.q),index);renderTopics();$("fg-workspace").scrollIntoView({behavior:window.matchMedia("(prefers-reduced-motion: reduce)").matches?"auto":"smooth"}); $("fg-workspace-title").setAttribute("tabindex","-1"); $("fg-workspace-title").focus({preventScroll:true});});
      $("fg-topics").append(button);
    });
    $("fg-questions").replaceChildren();
    [0,1,3,4,5].forEach(index=>{
      const button = el("button","",tr(topics[index].q)); button.type="button";
      button.addEventListener("click",()=>{selected=index;add(tr(topics[index].q),index);renderTopics();}); $("fg-questions").append(button);
    });
  }
  function renderLibrary() {
    $("fg-filters").replaceChildren(); $("fg-library").replaceChildren();
    ["all","wellbeing","communication","daily","caregiver"].forEach(key=>{
      const button=el("button","",tr(labels[key])); button.type="button"; button.setAttribute("aria-pressed",String(key===filter));
      button.addEventListener("click",()=>{filter=key;renderLibrary();}); $("fg-filters").append(button);
    });
    library.filter(item=>filter==="all"||item.category===filter).forEach(item=>{
      const card=el("article","fg-library-card"), details=el("details");
      details.append(el("summary","",tr(["Read more","اقرأ المزيد"])),el("p","",tr(item.detail)));
      card.append(el("h3","",tr(item.title)),el("p","",tr(item.desc)),details); $("fg-library").append(card);
    });
  }
  function render() {
    language = window.NafasFamilyI18n?.getLanguage() === "ar" ? "ar" : "en";
    page.querySelectorAll("[data-fg]").forEach(node=>{node.textContent=tr(labels[node.dataset.fg] || ["",""]);});
    page.querySelectorAll("[data-fg-aria]").forEach(node=>node.setAttribute("aria-label",tr(labels[node.dataset.fgAria])));
    page.querySelectorAll("[data-fg-placeholder]").forEach(node=>node.placeholder=tr(labels[node.dataset.fgPlaceholder]));
    const select=$("fg-prompt-select"), previous=select.value; select.replaceChildren();
    const initial=el("option","",tr(labels.choose)); initial.value=""; select.append(initial);
    prompts.forEach((prompt,index)=>{const option=el("option","",tr(prompt[0])); option.value=String(index); select.append(option);}); select.value=previous;
    $("fg-prompt-response").textContent=select.dataset.selected ? tr(prompts[Number(select.dataset.selected)-1][1]) : "";
    $("fg-related").replaceChildren();
    related.forEach(([href,name,title,desc])=>{
      const link=el("a","fg-related-link"), text=el("span");
      link.href=href; text.append(el("strong","",tr(title)),el("small","",tr(desc))); link.append(mark(name),text); $("fg-related").append(link);
    });
    renderTopics(); renderLibrary(); renderConversation();
  }
  $("fg-form").addEventListener("submit",e=>{e.preventDefault();const input=$("fg-input"), q=input.value.trim();if(!q)return;selected=-1;add(q,responseIndex(q.toLowerCase()));input.value="";renderTopics();});
  $("fg-new").addEventListener("click",()=>{active=null;selected=-1;$("fg-input").value="";renderTopics();renderConversation();$("fg-input").focus();});
  $("fg-delete").addEventListener("click",()=>{if(!active||!window.confirm(tr(labels.confirmDelete)))return;conversations=conversations.filter(c=>c!==active);active=null;selected=-1;persist();renderTopics();renderConversation();});
  $("fg-prompt-form").addEventListener("submit",e=>{e.preventDefault();const select=$("fg-prompt-select");if(!select.value)return;select.dataset.selected=String(Number(select.value)+1);$("fg-prompt-response").textContent=tr(prompts[Number(select.value)][1]);});
  window.addEventListener("nafas:language-change",render);
  render();
});
