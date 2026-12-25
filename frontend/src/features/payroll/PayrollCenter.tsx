import { useState } from 'react';
import { BadgeDollarSign, CalendarDays, FileText, Plus, Users, Wallet } from 'lucide-react';

type Language = 'fa' | 'en';
export default function PayrollCenter({ language }: { language: Language }) {
  const fa = language === 'fa';
  const [tab, setTab] = useState<'overview'|'employees'|'components'>('overview');
  const labels = fa
    ? { title:'حقوق و دستمزد', subtitle:'مدیریت کارکنان، اجزای حقوق و دوره‌های پرداخت', overview:'نمای کلی', employees:'کارکنان', components:'اجزای حقوق', period:'دوره جاری', gross:'حقوق ناخالص', deductions:'کسورات', net:'خالص پرداختی', runs:'دوره‌های حقوق', setup:'پیکربندی قوانین', note:'نرخ‌ها و قواعد مالیات و بیمه باید مطابق حوزه قضایی شرکت تنظیم و تأیید شوند.', add:'افزودن مورد' }
    : { title:'Payroll & HR', subtitle:'Manage employees, compensation components and payroll periods', overview:'Overview', employees:'Employees', components:'Pay components', period:'Current period', gross:'Gross earnings', deductions:'Deductions', net:'Net pay', runs:'Payroll runs', setup:'Rule configuration', note:'Tax and insurance rules must be configured and validated for the company jurisdiction.', add:'Add item' };
  return <div className="page-heading" style={{display:'block'}}>
    <div className="eyebrow"><span className="live-dot"/> {fa?'منابع انسانی و امور مالی':'HUMAN RESOURCES & FINANCE'}</div>
    <h1>{labels.title}</h1><p>{labels.subtitle}</p>
    <div style={{display:'flex',gap:10,flexWrap:'wrap',margin:'22px 0'}}>
      {(['overview','employees','components'] as const).map(x=><button key={x} className={tab===x?'primary-button':'date-button'} onClick={()=>setTab(x)}>{x==='overview'?labels.overview:x==='employees'?labels.employees:labels.components}</button>)}
    </div>
    {tab==='overview' ? <>
      <div className="metrics-grid">
        {[{icon:Users,label:labels.employees},{icon:BadgeDollarSign,label:labels.gross},{icon:Wallet,label:labels.deductions},{icon:FileText,label:labels.net}].map((x,i)=><article className="metric-card" key={i}><div className="metric-top"><span className="metric-icon blue"><x.icon size={20}/></span></div><p className="metric-label">{x.label}</p><strong className="metric-value">—</strong></article>)}
      </div>
      <section className="panel" style={{padding:24,marginTop:20}}><div className="panel-heading"><div><h2>{labels.runs}</h2><p>{labels.period}</p></div><button className="primary-button"><Plus size={16}/>{labels.add}</button></div><div className="empty-state"><CalendarDays size={24}/><p>{fa?'برای مشاهده اطلاعات، ابتدا شرکت و دوره حقوق را از طریق API تعریف کنید.':'Create a company payroll period through the API to begin.'}</p></div></section>
      <section className="panel" style={{padding:18,marginTop:16}}><b>{labels.setup}</b><p style={{color:'var(--muted)',fontSize:13}}>{labels.note}</p></section>
    </> : <section className="panel" style={{padding:24}}><div className="panel-heading"><div><h2>{tab==='employees'?labels.employees:labels.components}</h2><p>{fa?'اطلاعات از API شرکت بارگذاری می‌شود.':'Data is loaded from the company API.'}</p></div><button className="primary-button"><Plus size={16}/>{labels.add}</button></div><div className="empty-state">{fa?'هنوز داده‌ای برای نمایش وجود ندارد.':'No records to display yet.'}</div></section>}
  </div>;
}
