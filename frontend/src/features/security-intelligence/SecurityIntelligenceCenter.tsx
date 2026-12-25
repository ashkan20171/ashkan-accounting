import { useCallback, useEffect, useMemo, useState } from 'react';
import { Activity, AlertTriangle, CheckCircle2, CircleHelp, ClipboardCheck, RefreshCw, ShieldCheck, ShieldX, TrendingUp } from 'lucide-react';
import './security-intelligence.css';

type Language = 'fa' | 'en';
type Check = { checkCode:string; title:string; status:'Pass'|'Warning'|'Fail'; evidence:string; recommendation:string };
type Evaluation = { id:string; evaluatedAtUtc:string; score:number; overallStatus:'Pass'|'Warning'|'Fail'; summary:string };
type Detail = { evaluation:Evaluation; checks:Check[] };
type History = { page:number; pageSize:number; total:number; items:Evaluation[] };

const API = import.meta.env.VITE_API_URL ?? 'https://localhost:7001';
const companyId = () => sessionStorage.getItem('ashkan.companyId') ?? sessionStorage.getItem('ashkan.activeCompanyId') ?? '';

async function request<T>(path:string, init:RequestInit = {}):Promise<T> {
  const response = await fetch(`${API}${path}`, {
    ...init,
    headers: {
      'Content-Type':'application/json',
      Authorization:`Bearer ${sessionStorage.getItem('ashkan.accessToken') ?? ''}`,
      ...(init.headers ?? {})
    }
  });
  if (!response.ok) throw new Error(`HTTP ${response.status}`);
  return response.status === 204 ? undefined as T : response.json();
}

export default function SecurityIntelligenceCenter({language}:{language:Language}) {
  const fa = language === 'fa';
  const id = companyId();
  const [history,setHistory] = useState<History|null>(null);
  const [detail,setDetail] = useState<Detail|null>(null);
  const [busy,setBusy] = useState(false);
  const [evaluating,setEvaluating] = useState(false);
  const [error,setError] = useState('');
  const [selected,setSelected] = useState('');
  const labels = fa ? {
    eyebrow:'SECURITY INTELLIGENCE', title:'هوشمندی امنیتی و انطباق', subtitle:'ارزیابی وضعیت امنیتی، شواهد کنترل‌ها و روند بهبود سازمان',
    score:'امتیاز امنیتی', status:'وضعیت ارزیابی', pass:'موفق', warning:'نیازمند توجه', fail:'ناموفق',
    controls:'کنترل‌های ارزیابی‌شده', history:'تاریخچه ارزیابی‌ها', run:'اجرای ارزیابی جدید', refresh:'بروزرسانی',
    evidence:'شواهد و پیشنهاد اصلاح', noHistory:'هنوز ارزیابی‌ای ثبت نشده است.', noDetail:'برای مشاهده جزئیات، یک ارزیابی را انتخاب کن.',
    loading:'در حال دریافت اطلاعات...', evaluating:'در حال ارزیابی...', empty:'کنترلی برای نمایش وجود ندارد.',
    date:'زمان ارزیابی', recommendation:'پیشنهاد اصلاح', evidenceLabel:'شواهد', admin:'این بخش فقط برای مدیر شرکت در دسترس است.',
    scope:'این امتیاز، شاخص داخلی مبتنی بر قواعد است و گواهی رسمی یا تأییدیه انطباق قانونی محسوب نمی‌شود.'
  } : {
    eyebrow:'SECURITY INTELLIGENCE', title:'Security Intelligence & Compliance', subtitle:'Assess security posture, control evidence and improvement trends',
    score:'Security score', status:'Evaluation status', pass:'Passed', warning:'Needs attention', fail:'Failed',
    controls:'Assessed controls', history:'Evaluation history', run:'Run new assessment', refresh:'Refresh',
    evidence:'Evidence & recommendations', noHistory:'No assessments have been recorded yet.', noDetail:'Select an assessment to inspect its details.',
    loading:'Loading assessment data...', evaluating:'Evaluating...', empty:'No controls to display.',
    date:'Evaluation date', recommendation:'Recommendation', evidenceLabel:'Evidence', admin:'This area is available to CompanyAdmin only.',
    scope:'This is an internal rule-based score, not a formal certification or legal compliance attestation.'
  };

  const load = useCallback(async (preferredId?:string) => {
    if (!id) { setError(fa?'شناسه شرکت فعال در نشست پیدا نشد.':'Active company ID was not found in the session.'); return; }
    setBusy(true); setError('');
    try {
      const result = await request<History>(`/api/companies/${id}/security-compliance/history?page=1&pageSize=30`);
      setHistory(result);
      const target = preferredId ?? selected ?? result.items?.[0]?.id ?? '';
      if (target) {
        const d = await request<Detail>(`/api/companies/${id}/security-compliance/${target}`);
        setDetail(d); setSelected(target);
      } else { setDetail(null); setSelected(''); }
    } catch {
      setError(fa?'دریافت اطلاعات ناموفق بود. دسترسی مدیر شرکت و فعال بودن API را بررسی کن.':'Unable to load assessments. Check CompanyAdmin access and API availability.');
    } finally { setBusy(false); }
  },[id,fa,selected]);

  useEffect(()=>{ void load(); },[load]);

  const runEvaluation = async () => {
    if (!id) return;
    setEvaluating(true); setError('');
    try {
      const result = await request<Evaluation & {checks:Check[]}>(`/api/companies/${id}/security-compliance/evaluate`,{method:'POST'});
      await load(result.id);
    } catch {
      setError(fa?'اجرای ارزیابی انجام نشد. مجوز مدیر شرکت و API را بررسی کن.':'Assessment failed. Verify CompanyAdmin permission and API availability.');
    } finally { setEvaluating(false); }
  };

  const counts = useMemo(()=>({
    pass:detail?.checks.filter(x=>x.status==='Pass').length ?? 0,
    warning:detail?.checks.filter(x=>x.status==='Warning').length ?? 0,
    fail:detail?.checks.filter(x=>x.status==='Fail').length ?? 0
  }),[detail]);
  const statusLabel = (s:string) => s==='Pass'?labels.pass:s==='Fail'?labels.fail:labels.warning;
  const scoreColor = (s:string) => s==='Pass'?'good':s==='Fail'?'bad':'warn';

  return <section className="si-page" dir={fa?'rtl':'ltr'}>
    <header className="si-header">
      <div><span className="si-eyebrow"><i/> {labels.eyebrow}</span><h1>{labels.title}</h1><p>{labels.subtitle}</p></div>
      <div className="si-actions">
        <button onClick={()=>void load()} disabled={busy||evaluating}><RefreshCw size={16}/>{labels.refresh}</button>
        <button className="primary" onClick={()=>void runEvaluation()} disabled={evaluating||busy}><ClipboardCheck size={16}/>{evaluating?labels.evaluating:labels.run}</button>
      </div>
    </header>

    {error&&<div className="si-error"><AlertTriangle size={17}/>{error}</div>}
    {busy&&!history?<div className="si-loading"><RefreshCw className="si-spin"/>{labels.loading}</div>:<>
      <div className="si-overview">
        <article className="si-score-card">
          <div className="si-score-top"><span>{labels.score}</span><ShieldCheck size={20}/></div>
          <div className="si-score-value"><strong>{detail?.evaluation.score ?? '—'}</strong><small>/100</small></div>
          <div className="si-score-track"><i style={{width:`${detail?.evaluation.score ?? 0}%`}}/></div>
          <span className={`si-status ${scoreColor(detail?.evaluation.overallStatus??'Warning')}`}>{detail?statusLabel(detail.evaluation.overallStatus):'—'}</span>
        </article>
        <article className="si-count-card"><span className="si-count-icon good"><CheckCircle2/></span><small>{labels.pass}</small><strong>{counts.pass}</strong></article>
        <article className="si-count-card"><span className="si-count-icon warn"><CircleHelp/></span><small>{labels.warning}</small><strong>{counts.warning}</strong></article>
        <article className="si-count-card"><span className="si-count-icon bad"><ShieldX/></span><small>{labels.fail}</small><strong>{counts.fail}</strong></article>
      </div>

      <div className="si-main-grid">
        <article className="si-panel si-history">
          <div className="si-panel-head"><div><h2>{labels.history}</h2><p>{history?.total??0} {fa?'ارزیابی ثبت‌شده':'recorded assessments'}</p></div><TrendingUp size={19}/></div>
          {!history?.items?.length?<p className="si-empty">{labels.noHistory}</p>:history.items.map(item=><button key={item.id} className={`si-history-item ${selected===item.id?'active':''}`} onClick={()=>{setSelected(item.id);void load(item.id);}}>
            <span className={`si-mini-score ${scoreColor(item.overallStatus)}`}>{item.score}</span>
            <span className="si-history-meta"><b>{new Date(item.evaluatedAtUtc).toLocaleString(fa?'fa-IR':'en-GB')}</b><small>{item.summary}</small></span>
            <span className={`si-status ${scoreColor(item.overallStatus)}`}>{statusLabel(item.overallStatus)}</span>
          </button>)}
        </article>

        <article className="si-panel si-details">
          <div className="si-panel-head"><div><h2>{labels.evidence}</h2><p>{detail?new Date(detail.evaluation.evaluatedAtUtc).toLocaleString(fa?'fa-IR':'en-GB'):labels.date}</p></div><Activity size={19}/></div>
          {!detail?<p className="si-empty">{labels.noDetail}</p>:detail.checks.length===0?<p className="si-empty">{labels.empty}</p>:<div className="si-check-list">
            {detail.checks.map(check=><section className="si-check" key={check.checkCode}>
              <div className="si-check-head"><div><b>{check.title}</b><small>{check.checkCode}</small></div><span className={`si-status ${scoreColor(check.status)}`}>{statusLabel(check.status)}</span></div>
              <p><strong>{labels.evidenceLabel}:</strong> {check.evidence}</p>
              <p className="si-recommendation"><strong>{labels.recommendation}:</strong> {check.recommendation}</p>
            </section>)}
          </div>}
        </article>
      </div>
      <p className="si-disclaimer"><ShieldCheck size={15}/>{labels.scope}</p>
    </>}
  </section>;
}
