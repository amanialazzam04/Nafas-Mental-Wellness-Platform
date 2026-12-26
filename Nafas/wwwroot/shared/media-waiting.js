(() => {
  const root=document.documentElement, button=document.getElementById('language');
  function apply(lang) {
    root.lang=lang; root.dir=lang==='ar'?'rtl':'ltr';
    document.querySelectorAll('[data-ar][data-en]').forEach(el=>{el.textContent=el.dataset[lang];});
    button.textContent=lang==='ar'?'English':'العربية';
  }
  const key='nafas.languagePreference.v1';
  try { const saved=localStorage.getItem(key); if(saved==='ar'||saved==='en') apply(saved); } catch {}
  button.addEventListener('click',()=>{
    const lang=root.lang==='ar'?'en':'ar'; apply(lang);
    try { localStorage.setItem(key,lang); } catch {}
  });
  document.getElementById('join-form')?.addEventListener('submit',async e=>{
    e.preventDefault();
    const form=e.currentTarget, result=document.getElementById('join-result');
    try {
      const response=await fetch(form.action,{method:'POST',body:new FormData(form),credentials:'same-origin',cache:'no-store'});
      if(!response.ok) throw new Error();
      // The media UI is deferred. Never persist or log the returned token.
      result.textContent=root.lang==='ar'?'تم التحقق من صلاحية الانضمام.':'Join access verified.';
    } catch { result.textContent=root.lang==='ar'?'الانضمام غير متاح.':'Joining is unavailable.'; }
  });
})();
