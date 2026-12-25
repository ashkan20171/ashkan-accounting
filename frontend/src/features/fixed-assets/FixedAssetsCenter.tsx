import { useState } from 'react';
import { Building2, Calculator, FileText, Plus, TrendingDown } from 'lucide-react';

type Language = 'fa' | 'en';
export default function FixedAssetsCenter({ language }: { language: Language }) {
  const fa=language==='fa';
  const [tab,setTab]=useState<'overview'|'assets'|'depreciation'>('overview');
  const t=fa
    ? {title:'دارایی‌های ثابت',sub:'مدیریت اموال، ارزش دفتری و استهلاک',overview:'نمای کلی',assets:'فهرست دارایی‌ها',dep:'استهلاک',count:'تعداد دارایی‌ها',cost:'بهای تمام‌شده',acc:'استهلاک انباشته',book:'ارزش دفتری',schedule:'برنامه استهلاک',note:'روش و نرخ استهلاک باید بر اساس سیاست حسابداری شرکت تنظیم و بررسی شود.',add:'ثبت دارایی'}
    : {title:'Fixed Assets',sub:'Manage assets, carrying values and depreciation',overview:'Overview',assets:'Asset register',dep:'Depreciation',count:'Asset count',cost:'Acquisition cost',acc:'Accumulated depreciation',book:'Net book value',schedule:'Depreciation schedule',note:'Depreciation methods and rates must follow the company accounting policy.',add:'Add asset'};
  return <div className="page-heading" style={{display:'block'}}>
    <div className="eyebrow"><span className="live-dot"/> {fa?'اموال و سرمایه‌گذاری ثابت':'PROPERTY & CAPITAL ASSETS'}</div>
    <h1>{t.title}</h1><p>{t.sub}</p>
    <div style={{display:'flex',gap:10,flexWrap:'wrap',margin:'22px 0'}}>
      {(['overview','assets','depreciation'] as const).map(x=><button key={x} className={tab===x?'primary-button':'date-button'} onClick={()=>setTab(x)}>{x==='overview'?t.overview:x==='assets'?t.assets:t.dep}</button>)}
    </div>
    {tab==='overview'?<>
      <div className="metrics-grid">
        {[{icon:Building2,label:t.count},{icon:Calculator,label:t.cost},{icon:TrendingDown,label:t.acc},{icon:FileText,label:t.book}].map((x,i)=><article className="metric-card" key={i}><div className="metric-top"><span className="metric-icon blue"><x.icon size={20}/></span></div><p className="metric-label">{x.label}</p><strong className="metric-value">—</strong></article>)}
      </div>
      <section className="panel" style={{padding:24,marginTop:20}}><div className="panel-heading"><div><h2>{t.schedule}</h2><p>{fa?'گزارش دوره‌ای استهلاک':'Periodic depreciation report'}</p></div><button className="primary-button"><Plus size={16}/>{t.add}</button></div><div className="empty-state">{fa?'برای نمایش اطلاعات، ابتدا دسته‌بندی و دارایی را از طریق API ثبت کنید.':'Register asset categories and assets through the API to begin.'}</div></section>
      <section className="panel" style={{padding:18,marginTop:16}}><b>{fa?'نکته حسابداری':'Accounting note'}</b><p style={{color:'var(--muted)',fontSize:13}}>{t.note}</p></section>
    </>:<section className="panel" style={{padding:24}}><div className="panel-heading"><div><h2>{tab==='assets'?t.assets:t.dep}</h2></div></div><div className="empty-state">{fa?'اطلاعات از API شرکت بارگذاری می‌شود.':'Company data will be loaded from the API.'}</div></section>}
  </div>;
}
