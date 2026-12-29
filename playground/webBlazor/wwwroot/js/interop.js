window.scrollTop = (elementId) => {
    const el = document.getElementById(elementId);
    if(el){
        el.scrollTo({
             top: 0,
             behavior: 'smooth' 
            });
    }
}
window.initialiseButton = ()=>{

    const outputArea = document.getElementById('outputPane');
    const scrollTopBtn = document.querySelector('.scroll-top-btn');

    const toggleBtn =()=>{
        if(!outputArea || !scrollTopBtn)
            return;

        const hasScrolled = outputArea.scrollTop > 120;
        const hasScroollableContent = outputArea.scrollHeight > outputArea.clientHeight;

        if(hasScroollableContent && hasScrolled){
            scrollTopBtn.classList.add('visible');
        } else {
            scrollTopBtn.classList.remove('visible');
        }
    }
    
    outputArea.addEventListener('scroll', toggleBtn);

    toggleBtn();
}

// ── LaTeX rendering (KaTeX) ──────────────────────────────────────────────────
window.renderLatex = (elementId, latex, displayMode) => {
    const el = document.getElementById(elementId);
    if (!el) return;

    if (!window.katex) {
        // KaTeX has not loaded (offline or CDN blocked): keep the source visible.
        el.textContent = latex;
        el.classList.add('latex-raw');
        return;
    }

    try {
        window.katex.render(latex, el, {
            displayMode: displayMode === true,
            throwOnError: false,
            strict: false,
            trust: false
        });
        el.classList.remove('latex-raw');
    } catch (e) {
        el.textContent = latex;
        el.classList.add('latex-raw');
    }
};

// ── Input preview ────────────────────────────────────────────────────────────
// The playground accepts two syntaxes: the grammar (σ [age > 18] (Student)) and
// LaTeX (\mathrm{\sigma}_{...}). Detection mirrors LaTeXToRaConverter.LooksLikeLaTeX
// so the badge and the engine agree on what the user typed.
window.detectInputSyntax = (text) => {
    const value = (text ?? '').trim();
    if (!value) return 'empty';

    return (value.includes('\\') || value.includes('_{') || value.includes('^{'))
        ? 'latex'
        : 'grammar';
};

// Renders the input as typed: LaTeX goes through KaTeX, the grammar is shown
// verbatim. Returns the detected syntax so the caller can label it.
window.renderInputPreview = (elementId, text) => {
    const syntax = window.detectInputSyntax(text);
    const el = document.getElementById(elementId);
    if (!el) return syntax;

    el.classList.toggle('latex-grammar', syntax === 'grammar');

    if (syntax !== 'latex') {
        el.textContent = (text ?? '').trim();
        return syntax;
    }

    window.renderLatex(elementId, (text ?? '').trim(), true);
    return syntax;
};

window.copyText = async (text) => {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        // Clipboard API needs a secure context; fall back to a hidden textarea.
        const ta = document.createElement('textarea');
        ta.value = text;
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        const ok = document.execCommand('copy');
        document.body.removeChild(ta);
        return ok;
    }
};

window.getTheme = () => {
    return localStorage.getItem('ra-theme') ?? 'light';
};


window.storeResult= (key, value) => {
    localStorage.setItem(key, value);
};
window.getResults = (key) => {
    return localStorage.getItem(key);
};

window.clearResults = (key) => {
    localStorage.removeItem(key);
}
window.setTheme = (theme) => {
    localStorage.setItem('ra-theme', theme);
    document.documentElement.setAttribute('data-theme', theme);
};
 
(function () {
    const saved = localStorage.getItem('ra-theme');
    if (saved) document.documentElement.setAttribute('data-theme', saved);
})();