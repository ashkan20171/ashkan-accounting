import { useCallback, useEffect, useMemo, useState } from 'react';
import { Activity, AlertTriangle, CheckCircle2, Mail, RefreshCw, Send, ShieldAlert, TrendingUp } from 'lucide-react';
import { Area, AreaChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis, Bar, BarChart } from 'recharts';
import './email-analytics.css';

type Language = 'fa' | 'en';
type Overview = {
  periodDays: number; fromUtc: string; toUtc: string;
  totals: { created:number; acceptedOrSent:number; delivered:number; hardBounce:number; softBounce:number; complaint:number; failed:number; pending:number; deliveryRatePercent:number; hardBounceRatePercent:number; softBounceRatePercent:number; complaintRatePercent:number; failureRatePercent:number };
  statusBreakdown: {status:string;count:number}[];
  providerEvents: {eventType:string;count:number}[];
  daily: {date:string;total:number;delivered:number;bounced:number;complained:number;failed:number}[];
  providers: {provider:string;total:number;delivered:number;bounced:number;complaints:number}[];
  campaigns: {campaignId:string;recipients:number;sent:number;failed:number;suppressed:number}[];
};
type EventItem = {id:string;providerEventId:string;eventType:string;outboxMessageId:string;recipient:string;providerOccurredAtUtc:string;receivedAtUtc:string;detail:string|null};
type EventPage = {page:number;pageSize:number;total:number;pages:number;items:EventItem[]};

const number = (v:number, fa:boolean) => new Intl.NumberFormat(fa?'fa-IR':'en-US').format(v);
const percent = (v:number, fa:boolean) => `${new Intl.NumberFormat(fa?'fa-IR':'en-US',{maximumFractionDigits:2}).format(v)}%`;
const dateLabel = (v:string, fa:boolean) => new Intl.DateTimeFormat(fa?'fa-IR':'en-GB',{month:'short',day:'numeric'}).format(new Date(v));
const dateTime = (v:string, fa:boolean) => new Intl.DateTimeFormat(fa?'fa-IR':'en-GB',{dateStyle:'medium',timeStyle:'short'}).format(new Date(v));

export default function EmailAnalyticsCenter({language}:{language:Language}) {
  const fa=language==='fa';
  const companyId=sessionStorage.getItem('ashkan.activeCompanyId') || '';
  const token=sessionStorage.getItem('ashkan.accessToken') || '';
  const [days,setDays]=useState(30);
  const [overview,setOverview]=useState<Overview|null>(null);
  const [events,setEvents]=useState<EventPage|null>(null);
  const [eventType,setEventType]=useState('');
  const [page,setPage]=useState(1);
  const [loading,setLoading]=useState(true);
  const [error,setError]=useState('');
  const [lastUpdated,setLastUpdated]=useState<Date|null>(null);

  const t=useMemo(()=>fa?{
    eyebrow:'مرکز تحلیل ایمیل',title:'تحلیل تحویل‌پذیری ایمیل',subtitle:'عملکرد ارسال، کیفیت تحویل و اعتبار فرستنده را در یک نگاه بررسی کنید.',
    refresh:'به‌روزرسانی',period:'بازه زمانی',days7:'۷ روز',days30:'۳۰ روز',days90:'۹۰ روز',days365:'یک سال',
    delivered:'تحویل موفق',bounce:'بازگشت سخت',soft:'بازگشت موقت',complaint:'شکایت کاربران',failed:'ارسال ناموفق',pending:'در انتظار',
    deliveryRate:'نرخ تحویل',hardRate:'نرخ Hard Bounce',complaintRate:'نرخ شکایت',total:'کل ایمیل‌ها',
    trend:'روند ارسال و تحویل',providers:'عملکرد ارائه‌دهندگان',campaigns:'عملکرد کمپین‌ها',events:'رویدادهای اخیر',
    provider:'ارائه‌دهنده',volume:'تعداد',sent:'ارسال‌شده',recipient:'گیرنده',event:'رویداد',occurred:'زمان وقوع',detail:'جزئیات',
    all:'همه رویدادها',noData:'داده‌ای برای این بازه وجود ندارد.',noEvents:'رویدادی ثبت نشده است.',
    loading:'در حال دریافت اطلاعات…',loadError:'دریافت اطلاعات تحلیلی ناموفق بود. دسترسی مدیر شرکت و اتصال API را بررسی کنید.',
    updated:'آخرین به‌روزرسانی',previous:'قبلی',next:'بعدی',page:'صفحه',of:'از',
    noCompany:'شرکت فعالی انتخاب نشده است.',rateNote:'محاسبه بر اساس ایمیل‌های تعیین‌تکلیف‌شده؛ موارد در انتظار در مخرج لحاظ نمی‌شوند.',
    campaignRecipients:'گیرندگان',campaignSent:'ارسال',campaignFailed:'ناموفق',campaignSuppressed:'حذف‌شده'
  }:{
    eyebrow:'EMAIL INTELLIGENCE',title:'Email deliverability analytics',subtitle:'Monitor sending performance, delivery quality and sender reputation in one place.',
    refresh:'Refresh',period:'Date range',days7:'7 days',days30:'30 days',days90:'90 days',days365:'1 year',
    delivered:'Delivered',bounce:'Hard bounce',soft:'Soft bounce',complaint:'Complaints',failed:'Failed',pending:'Pending',
    deliveryRate:'Delivery rate',hardRate:'Hard bounce rate',complaintRate:'Complaint rate',total:'Total emails',
    trend:'Sending & delivery trend',providers:'Provider performance',campaigns:'Campaign performance',events:'Recent events',
    provider:'Provider',volume:'Volume',sent:'Sent',recipient:'Recipient',event:'Event',occurred:'Occurred',detail:'Details',
    all:'All events',noData:'No data for this period.',noEvents:'No events recorded.',
    loading:'Loading analytics…',loadError:'Unable to load analytics. Check CompanyAdmin access and API connectivity.',
    updated:'Last updated',previous:'Previous',next:'Next',page:'Page',of:'of',
    noCompany:'No active company selected.',rateNote:'Rates use terminal delivery outcomes; pending messages are excluded from the denominator.',
    campaignRecipients:'Recipients',campaignSent:'Sent',campaignFailed:'Failed',campaignSuppressed:'Suppressed'
  },[fa]);

  const load=useCallback(async()=>{
    if(!companyId){setError(t.noCompany);setLoading(false);return;}
    setLoading(true);setError('');
    try {
      const headers={Authorization:`Bearer ${token}`};
      const base=`/api/companies/${companyId}/email-management/analytics`;
      const [a,b]=await Promise.all([
        fetch(`${base}/overview?days=${days}`,{headers}),
        fetch(`${base}/events?days=${days}&page=${page}&pageSize=10${eventType?`&eventType=${encodeURIComponent(eventType)}`:''}`,{headers})
      ]);
      if(!a.ok||!b.ok) throw new Error(`HTTP ${!a.ok?a.status:b.status}`);
      const [overviewData,eventData]=await Promise.all([a.json(),b.json()]);
      setOverview(overviewData as Overview);setEvents(eventData as EventPage);setLastUpdated(new Date());
    } catch {setError(t.loadError);} finally {setLoading(false);}
  },[companyId,token,days,page,eventType,t]);
  useEffect(()=>{void load();},[load]);

  const chartData=useMemo(()=>overview?.daily.map(x=>({...x,label:dateLabel(x.date,fa)}))??[],[overview,fa]);
  const cards=overview?[ 
    {label:t.total,value:number(overview.totals.created,fa),rate:null,icon:Mail,tone:'blue'},
    {label:t.deliveryRate,value:percent(overview.totals.deliveryRatePercent,fa),rate:t.delivered,icon:CheckCircle2,tone:'green'},
    {label:t.hardRate,value:percent(overview.totals.hardBounceRatePercent,fa),rate:t.bounce,icon:AlertTriangle,tone:'orange'},
    {label:t.complaintRate,value:percent(overview.totals.complaintRatePercent,fa),rate:t.complaint,icon:ShieldAlert,tone:'red'}
  ]:[];

  return <section className="email-analytics" dir={fa?'rtl':'ltr'}>
    <header className="ea-heading">
      <div><span className="ea-eyebrow"><Activity size={14}/>{t.eyebrow}</span><h1>{t.title}</h1><p>{t.subtitle}</p></div>
      <div className="ea-toolbar"><label>{t.period}<select value={days} onChange={e=>{setDays(Number(e.target.value));setPage(1);}}><option value={7}>{t.days7}</option><option value={30}>{t.days30}</option><option value={90}>{t.days90}</option><option value={365}>{t.days365}</option></select></label><button onClick={()=>void load()} disabled={loading}><RefreshCw size={15} className={loading?'ea-spin':''}/>{t.refresh}</button></div>
    </header>
    {lastUpdated&&<div className="ea-updated">{t.updated}: {dateTime(lastUpdated.toISOString(),fa)}</div>}
    {error&&<div className="ea-error"><AlertTriangle size={17}/>{error}</div>}
    {loading&&!overview?<div className="ea-loading"><RefreshCw className="ea-spin"/>{t.loading}</div>:overview&&<>
      <div className="ea-kpis">{cards.map((card,i)=><article className="ea-kpi" key={card.label}><div className={`ea-kpi-icon ${card.tone}`}><card.icon size={19}/></div><span>{card.label}</span><strong>{card.value}</strong>{card.rate&&<small>{number(i===1?overview.totals.delivered:i===2?overview.totals.hardBounce:overview.totals.complaint,fa)} {card.rate}</small>}</article>)}</div>
      <div className="ea-secondary-kpis">
        <div><span>{t.delivered}</span><b>{number(overview.totals.delivered,fa)}</b></div><div><span>{t.soft}</span><b>{number(overview.totals.softBounce,fa)}</b></div><div><span>{t.failed}</span><b>{number(overview.totals.failed,fa)}</b></div><div><span>{t.pending}</span><b>{number(overview.totals.pending,fa)}</b></div>
      </div>
      <div className="ea-grid">
        <article className="ea-panel ea-trend"><div className="ea-panel-title"><div><h2>{t.trend}</h2><p>{t.rateNote}</p></div><TrendingUp size={19}/></div>
          {chartData.length?<ResponsiveContainer width="100%" height={280}><AreaChart data={chartData} margin={{top:12,right:8,left:0,bottom:0}}><defs><linearGradient id="eaDelivered" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="#269b72" stopOpacity={.25}/><stop offset="95%" stopColor="#269b72" stopOpacity={0}/></linearGradient></defs><CartesianGrid strokeDasharray="3 3" vertical={false} stroke="var(--ea-grid)"/><XAxis dataKey="label" tick={{fontSize:11}} axisLine={false} tickLine={false}/><YAxis tick={{fontSize:11}} axisLine={false} tickLine={false}/><Tooltip/><Legend/><Area type="monotone" dataKey="total" name={t.total} stroke="#5279bd" fill="#5279bd" fillOpacity={.08}/><Area type="monotone" dataKey="delivered" name={t.delivered} stroke="#269b72" fill="url(#eaDelivered)" strokeWidth={2}/></AreaChart></ResponsiveContainer>:<div className="ea-empty">{t.noData}</div>}
        </article>
        <article className="ea-panel"><div className="ea-panel-title"><div><h2>{t.providers}</h2><p>{t.volume}</p></div><Send size={18}/></div>
          {overview.providers.length?<ResponsiveContainer width="100%" height={280}><BarChart data={overview.providers} layout="vertical" margin={{top:8,right:12,left:12,bottom:8}}><CartesianGrid strokeDasharray="3 3" horizontal={false} stroke="var(--ea-grid)"/><XAxis type="number" tick={{fontSize:10}} axisLine={false} tickLine={false}/><YAxis type="category" dataKey="provider" width={76} tick={{fontSize:11}} axisLine={false} tickLine={false}/><Tooltip/><Legend/><Bar dataKey="delivered" name={t.delivered} fill="#269b72" radius={[0,4,4,0]}/><Bar dataKey="bounced" name={t.bounce} fill="#d98b42" radius={[0,4,4,0]}/><Bar dataKey="complaints" name={t.complaint} fill="#c85a62" radius={[0,4,4,0]}/></BarChart></ResponsiveContainer>:<div className="ea-empty">{t.noData}</div>}
        </article>
      </div>
      <article className="ea-panel ea-table-panel"><div className="ea-panel-title"><div><h2>{t.campaigns}</h2><p>{t.campaignRecipients}</p></div></div><div className="ea-table-wrap"><table><thead><tr><th>{t.campaigns}</th><th>{t.campaignRecipients}</th><th>{t.campaignSent}</th><th>{t.campaignFailed}</th><th>{t.campaignSuppressed}</th></tr></thead><tbody>{overview.campaigns.map(c=><tr key={c.campaignId}><td><code>{c.campaignId.slice(0,8)}</code></td><td>{number(c.recipients,fa)}</td><td>{number(c.sent,fa)}</td><td>{number(c.failed,fa)}</td><td>{number(c.suppressed,fa)}</td></tr>)}{!overview.campaigns.length&&<tr><td colSpan={5} className="ea-empty-cell">{t.noData}</td></tr>}</tbody></table></div></article>
      <article className="ea-panel ea-table-panel"><div className="ea-events-head"><div className="ea-panel-title"><div><h2>{t.events}</h2><p>{number(events?.total??0,fa)} {t.event}</p></div></div><select value={eventType} onChange={e=>{setEventType(e.target.value);setPage(1);}}><option value="">{t.all}</option>{['delivered','bounce','soft_bounce','complaint','dropped','deferred'].map(x=><option key={x} value={x}>{x}</option>)}</select></div>
        <div className="ea-table-wrap"><table><thead><tr><th>{t.event}</th><th>{t.recipient}</th><th>{t.occurred}</th><th>{t.detail}</th></tr></thead><tbody>{events?.items.map(item=><tr key={item.id}><td><span className={`ea-event-tag ${item.eventType.includes('bounce')?'warn':item.eventType==='complaint'?'danger':item.eventType==='delivered'?'good':''}`}>{item.eventType}</span></td><td>{item.recipient}</td><td>{dateTime(item.providerOccurredAtUtc,fa)}</td><td className="ea-detail">{item.detail||'—'}</td></tr>)}{!events?.items.length&&<tr><td colSpan={4} className="ea-empty-cell">{t.noEvents}</td></tr>}</tbody></table></div>
        <div className="ea-pagination"><span>{t.page} {number(events?.page??1,fa)} {t.of} {number(Math.max(events?.pages??1,1),fa)}</span><div><button disabled={!events||page<=1||loading} onClick={()=>setPage(x=>Math.max(1,x-1))}>{t.previous}</button><button disabled={!events||page>=(events.pages||1)||loading} onClick={()=>setPage(x=>x+1)}>{t.next}</button></div></div>
      </article>
    </>}
  </section>;
}
