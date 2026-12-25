import { useEffect, useMemo, useState } from 'react';
import { StimulsoftViewer } from 'stimulsoft-viewer-react';
import { FileBarChart, FileText, Landmark, Scale, Wallet } from 'lucide-react';
import './reports.css';

type ReportItem = { id: string; titleFa: string; titleEn: string; descriptionFa: string; descriptionEn: string; icon: typeof FileText; available: boolean };
const reports: ReportItem[] = [
  { id: 'FiscalYearOverview', titleFa: 'خلاصه سال مالی', titleEn: 'Fiscal year overview', descriptionFa: 'نمای کلی اطلاعات شرکت و دوره مالی انتخاب‌شده', descriptionEn: 'Company and selected fiscal year overview', icon: FileBarChart, available: true },
  { id: 'TrialBalance', titleFa: 'تراز آزمایشی', titleEn: 'Trial balance', descriptionFa: 'جمع گردش بدهکار و بستانکار حساب‌ها', descriptionEn: 'Debit and credit movements by account', icon: Scale, available: false },
  { id: 'ProfitAndLoss', titleFa: 'سود و زیان', titleEn: 'Profit & loss', descriptionFa: 'گزارش عملکرد مالی در بازه انتخابی', descriptionEn: 'Financial performance for the selected period', icon: Landmark, available: false },
  { id: 'CashFlow', titleFa: 'جریان وجوه نقد', titleEn: 'Cash flow', descriptionFa: 'ورودی‌ها و خروجی‌های نقدی', descriptionEn: 'Cash inflows and outflows', icon: Wallet, available: false },
];
export default function ReportsCenter({ language }: { language: 'fa' | 'en' }) {
  const rtl = language === 'fa';
  const companyId = sessionStorage.getItem('ashkan.activeCompanyId') ?? '';
  const [selected, setSelected] = useState('FiscalYearOverview');
  const [fiscalYears, setFiscalYears] = useState<{id:string;title:string;startDate:string;endDate:string;isActive:boolean;isClosed:boolean}[]>([]);
  const [fiscalYearId, setFiscalYearId] = useState(sessionStorage.getItem('ashkan.activeFiscalYearId') ?? '');
  const [loadError, setLoadError] = useState('');
  const [viewerTicket, setViewerTicket] = useState('');
  const [ticketLoading, setTicketLoading] = useState(false);
  useEffect(() => {
    if (!companyId) return;
    const token = sessionStorage.getItem('ashkan.accessToken');
    fetch(`${import.meta.env.VITE_API_URL ?? 'https://localhost:7001'}/api/companies/${companyId}/fiscal-years`, { headers: { Authorization: `Bearer ${token}` } })
      .then(async response => { if (!response.ok) throw new Error('Unable to load fiscal years'); return response.json(); })
      .then((items: typeof fiscalYears) => { setFiscalYears(items); const current = items.find(x => x.id === fiscalYearId) ?? items.find(x => x.isActive && !x.isClosed); if (current) { setFiscalYearId(current.id); sessionStorage.setItem('ashkan.activeFiscalYearId', current.id); } })
      .catch(() => setLoadError(rtl ? 'دریافت سال‌های مالی ناموفق بود.' : 'Could not load fiscal years.'));
  }, [companyId]);
  const selectedReport = useMemo(() => reports.find(x => x.id === selected)!, [selected]);
  const viewerProperties = useMemo(() => ({ ticket: viewerTicket }), [viewerTicket]);
  const [showViewer, setShowViewer] = useState(false);
  return <section className="reports-page" dir={rtl ? 'rtl' : 'ltr'}>
    <div className="reports-heading"><div><span className="reports-eyebrow">{rtl ? 'مرکز گزارش‌گیری' : 'REPORTING CENTER'}</span><h1>{rtl ? 'گزارش‌های مالی و مدیریتی' : 'Financial & management reports'}</h1><p>{rtl ? 'گزارش‌ها با موتور Stimulsoft تولید، مشاهده و خروجی گرفته می‌شوند.' : 'Reports are rendered, viewed and exported with Stimulsoft.'}</p></div><span className="stimulsoft-mark">STIMULSOFT</span></div>
    <div className="report-filters"><label>{rtl ? 'سال مالی' : 'Fiscal year'}<select value={fiscalYearId} onChange={event => { setFiscalYearId(event.target.value); sessionStorage.setItem('ashkan.activeFiscalYearId', event.target.value); }}><option value="">{rtl ? 'انتخاب سال مالی' : 'Select fiscal year'}</option>{fiscalYears.map(year => <option key={year.id} value={year.id}>{year.title}{year.isClosed ? (rtl ? ' (بسته‌شده)' : ' (Closed)') : year.isActive ? (rtl ? ' (فعال)' : ' (Active)') : ''}</option>)}</select>{loadError && <small>{loadError}</small>}</label></div>
    <div className="reports-layout"><aside className="reports-list"><h2>{rtl ? 'کتابخانه گزارش‌ها' : 'Report library'}</h2>{reports.map(item => <button key={item.id} disabled={!item.available} className={`report-choice ${selected === item.id ? 'selected' : ''} ${!item.available ? 'report-coming-soon' : ''}`} onClick={() => { if (!item.available) return; setSelected(item.id); setShowViewer(false); }}><item.icon size={19}/><span><b>{rtl ? item.titleFa : item.titleEn}</b><small>{rtl ? item.descriptionFa : item.descriptionEn}</small>{!item.available && <em>{rtl ? 'به‌زودی' : 'Coming soon'}</em>}</span></button>)}</aside>
      <div className="report-workspace"><div className="report-workspace-head"><div><h2>{rtl ? selectedReport.titleFa : selectedReport.titleEn}</h2><p>{rtl ? 'خروجی و چاپ از طریق نمایشگر Stimulsoft' : 'Preview and export with Stimulsoft Viewer'}</p></div><button className="report-run" disabled={ticketLoading || !fiscalYearId || !selectedReport.available} onClick={async () => { setTicketLoading(true); setLoadError(''); try { const token = sessionStorage.getItem('ashkan.accessToken'); const response = await fetch(`${import.meta.env.VITE_API_URL ?? 'https://localhost:7001'}/api/reports/viewer-ticket`, { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` }, body: JSON.stringify({ companyId, fiscalYearId }) }); if (!response.ok) throw new Error('Ticket request failed'); const data = await response.json(); setViewerTicket(data.ticket); setShowViewer(true); } catch { setLoadError(rtl ? 'ایجاد نشست امن گزارش ناموفق بود.' : 'Could not create a secure report session.'); } finally { setTicketLoading(false); } }}>{ticketLoading ? (rtl ? 'در حال آماده‌سازی…' : 'Preparing…') : (rtl ? 'اجرای گزارش' : 'Run report')}</button></div>
        {showViewer ? (companyId && fiscalYearId ? <div className="stimulsoft-frame"><StimulsoftViewer requestUrl={`${import.meta.env.VITE_API_URL ?? 'https://localhost:7001'}/Viewer/{action}`} action="InitViewer" height="760px" properties={viewerProperties} /></div> : <div className="report-empty"><FileText size={34}/><b>{rtl ? 'شرکت و سال مالی را انتخاب کنید' : 'Select a company and fiscal year'}</b><span>{rtl ? 'برای اجرای گزارش، شناسه شرکت و سال مالی فعال باید در نشست کاربر موجود باشد.' : 'The active company and fiscal year must be selected in your session.'}</span></div>) : <div className="report-empty"><FileBarChart size={38}/><b>{rtl ? 'گزارش آماده اجراست' : 'Your report is ready'}</b><span>{rtl ? 'برای مشاهده، چاپ یا دریافت خروجی PDF و Excel، اجرای گزارش را انتخاب کنید.' : 'Run the report to preview, print or export to PDF and Excel.'}</span></div>}
      </div></div>
    <p className="reports-footnote">{rtl ? 'دسترسی گزارش‌ها بر اساس عضویت شرکت کنترل می‌شود. داده‌های مالی در سمت سرور و با محدوده شرکت/سال مالی مجاز بارگذاری خواهند شد.' : 'Report access is scoped to company membership. Financial data is loaded server-side within the authorized company and fiscal year.'}</p>
  </section>;
}
