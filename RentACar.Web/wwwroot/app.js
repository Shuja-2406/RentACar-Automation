// DriveNova Web — Complete Bilingual (EN/TR) + Live Currency (TRY/USD) + 4-Theme SPA
const USD_RATE = 35.0;

const state = {
  user: null,
  lang: 'en',
  currency: 'TRY',
  page: 'dashboard',
  theme: 'carbon-red',
  mode: 'dark',
  vehicles: [],
  customers: [],
  rentals: [],
  lookups: null,
  fleetFilter: { category: 'ALL', brand: 'ALL', autoOnly: false, availOnly: false, query: '', maxPrice: null, city: null, view: 'cards' },
  wizard: { step: 0, pickup: todayStr(0), ret: todayStr(3), branchId: null, fuelOut: 100, vehicle: null, customer: null, extras: [], payMethod: 'Card', quote: null },
  returnSelected: null,
  reportMode: 'contract',
  reportRentalId: null,
  carouselIndex: 0,
  carouselTimer: null
};

const SLIDES = [
  { img: '/images/model_lambo_huracan.jpg', name: 'LAMBORGHINI HURACÁN · TECNICA', meta: 'V10 Gasoline · Automatic · Rosso Mars · Istanbul', price: 18500 },
  { img: '/images/model_lambo_urus.jpg', name: 'LAMBORGHINI URUS · PERFORMANTE', meta: 'V8 Twin-Turbo · Automatic · Nero Noctis · Istanbul', price: 14500 },
  { img: '/images/model_audi_q7.jpg', name: 'AUDI Q7 · QUATTRO FLAGSHIP', meta: 'Diesel · Automatic · 7 Seats · Mythos Black', price: 6800 },
  { img: '/images/model_x5.jpg', name: 'BMW X5 · FLAGSHIP SUV', meta: '3.0L Diesel · Automatic · 5 Seats · Istanbul Airport', price: 6200 },
  { img: '/images/model_audi_a4.jpg', name: 'AUDI A4 · S-LINE EXECUTIVE', meta: 'Hybrid · Automatic · Daytona Grey · Istanbul', price: 4900 },
  { img: '/images/model_c200.jpg', name: 'MERCEDES-BENZ C200 · LUXURY', meta: 'Hybrid · Automatic · Selenite Silver · Ankara', price: 4800 },
  { img: '/images/model_vw_golf.jpg', name: 'VOLKSWAGEN GOLF · SPORT', meta: 'Gasoline · Automatic · Royal Red · Istanbul', price: 1950 },
  { img: '/images/model_suzuki_swift.jpg', name: 'SUZUKI SWIFT · URBAN HYBRID', meta: 'Hybrid · Automatic · Pearl Red · Istanbul Airport', price: 1200 }
];

const I18N = {
  en: {
    Login_Headline: 'DRIVE YOUR PERFECT JOURNEY',
    Login_Subtitle: 'Sign in to manage fleet, reservations, rentals & AI insights',
    Login_Welcome: 'Welcome back',
    Login_WelcomeSub: 'Please enter your account details',
    Login_Username: 'Username',
    Login_Password: 'Password',
    Login_SignIn: 'SIGN IN',
    Login_Invalid: 'Invalid username or password.',
    Menu_GroupOperations: 'OPERATIONS',
    Menu_GroupManagement: 'MANAGEMENT',
    Menu_GroupInsights: 'INSIGHTS',
    Menu_Dashboard: 'Dashboard',
    Menu_NewRental: 'New Rental',
    Menu_Returns: 'Vehicle Return',
    Menu_Reservations: 'Reservations',
    Menu_Fleet: 'Fleet & Vehicles',
    Menu_Customers: 'Customers',
    Menu_Maintenance: 'Maintenance',
    Menu_Lookups: 'Lookups',
    Menu_Users: 'Users',
    Menu_Payments: 'Payments',
    Menu_Reports: 'Reports',
    Menu_AiAssistant: 'AI Assistant',
    Btn_Logout: 'Sign Out',
    Btn_Theme: 'Theme',
    Btn_Rent: 'RENT NOW',
    Btn_Add: '+ Add',
    Btn_Delete: 'Delete',
    Btn_Refresh: 'Refresh',
    Btn_Save: 'Save',
    PerDay: '/day',
    All: 'All',
    AutoOnly: 'Automatic only',
    AvailOnly: 'Available only',
    Cards: 'Cards',
    Table: 'Table',
    AiSearch: '✨ AI Search',
    TotalFleet: 'Total Fleet',
    Available: 'Available',
    Rented: 'Rented',
    MonthRevenue: 'Monthly Revenue',
    Overdue: 'Overdue Rentals',
    ShowroomTitle: 'FEATURED SHOWROOM COLLECTION',
    RevChartTitle: '6-MONTH REVENUE OVERVIEW'
  },
  tr: {
    Login_Headline: 'MÜKEMMEL YOLCULUĞUNU SÜR',
    Login_Subtitle: 'Filo, rezervasyon, kiralama ve yapay zeka analizleri için giriş yapın',
    Login_Welcome: 'Tekrar hoş geldiniz',
    Login_WelcomeSub: 'Hesap bilgilerinizi girin',
    Login_Username: 'Kullanıcı Adı',
    Login_Password: 'Şifre',
    Login_SignIn: 'GİRİŞ YAP',
    Login_Invalid: 'Geçersiz kullanıcı adı veya şifre.',
    Menu_GroupOperations: 'OPERASYONLAR',
    Menu_GroupManagement: 'YÖNETİM',
    Menu_GroupInsights: 'ANALİZLER',
    Menu_Dashboard: 'Yönetim Paneli',
    Menu_NewRental: 'Yeni Kiralama',
    Menu_Returns: 'Araç İadesi',
    Menu_Reservations: 'Rezervasyonlar',
    Menu_Fleet: 'Filo ve Araçlar',
    Menu_Customers: 'Müşteriler',
    Menu_Maintenance: 'Bakım',
    Menu_Lookups: 'Tanımlar',
    Menu_Users: 'Kullanıcılar',
    Menu_Payments: 'Ödemeler',
    Menu_Reports: 'Raporlar',
    Menu_AiAssistant: 'Yapay Zeka Asistanı',
    Btn_Logout: 'Çıkış Yap',
    Btn_Theme: 'Tema',
    Btn_Rent: 'HEMEN KİRALA',
    Btn_Add: '+ Ekle',
    Btn_Delete: 'Sil',
    Btn_Refresh: 'Yenile',
    Btn_Save: 'Kaydet',
    PerDay: '/gün',
    All: 'Tümü',
    AutoOnly: 'Sadece Otomatik',
    AvailOnly: 'Sadece Müsait',
    Cards: 'Kartlar',
    Table: 'Tablo',
    AiSearch: '✨ AI Ara',
    TotalFleet: 'Toplam Filo',
    Available: 'Müsait',
    Rented: 'Kirada',
    MonthRevenue: 'Aylık Gelir',
    Overdue: 'Gecikmiş Kiralama',
    ShowroomTitle: 'ÖNE ÇIKAN SHOWROOM KOLEKSİYONU',
    RevChartTitle: 'SON 6 AYLIK GELİR GRAFİĞİ'
  }
};

function t(k) { return (I18N[state.lang] && I18N[state.lang][k]) || I18N.en[k] || k; }
function todayStr(offsetDays = 0) {
  const d = new Date(); d.setDate(d.getDate() + offsetDays);
  return d.toISOString().slice(0, 10);
}
function fmtDate(s) { return s ? new Date(s).toLocaleDateString(state.lang === 'tr' ? 'tr-TR' : 'en-GB') : '-'; }
function fmtMoney(tryVal) {
  const v = state.currency === 'USD' ? Math.round((Number(tryVal || 0) / USD_RATE)) : Math.round(Number(tryVal || 0));
  const sym = state.currency === 'USD' ? '$' : '₺';
  return `${sym}${v.toLocaleString('en-US')}`;
}
function toast(msg) {
  const host = document.getElementById('toast-host');
  const el = document.createElement('div');
  el.className = 'toast';
  el.textContent = msg;
  host.appendChild(el);
  setTimeout(() => el.remove(), 3600);
}
async function api(url, opts = {}) {
  const res = await fetch(url, {
    headers: { 'Content-Type': 'application/json', ...(opts.headers || {}) },
    ...opts
  });
  if (!res.ok) {
    let errMsg = `HTTP ${res.status}`;
    try { const j = await res.json(); errMsg = j.message || j.error || j.detail || errMsg; } catch {}
    throw new Error(errMsg);
  }
  const text = await res.text();
  return text ? JSON.parse(text) : null;
}

// ---------------- SHELL & GLOBAL CONTROLS ----------------
function applyStaticTranslations() {
  document.querySelectorAll('[data-i18n]').forEach(el => {
    el.textContent = t(el.dataset.i18n);
  });
  document.getElementById('login-lang-btn').textContent = state.lang === 'tr' ? 'English' : 'Türkçe';
  document.getElementById('btn-lang').textContent = state.lang === 'tr' ? 'English' : 'Türkçe';
  document.getElementById('btn-currency').textContent = state.currency === 'USD' ? '$ USD' : '₺ TRY';
  document.getElementById('btn-theme').textContent = `${t('Btn_Theme')} ▾`;
  const activeBtn = document.querySelector(`.nav-item[data-page="${state.page}"] span:last-child`);
  if (activeBtn) document.getElementById('active-section-title').textContent = activeBtn.textContent;
}

function updateNavIndicator() {
  const active = document.querySelector('.nav-item.active');
  const ind = document.getElementById('nav-indicator');
  if (active && ind) ind.style.top = `${active.offsetTop + 1}px`;
}

function openModal(title, html) {
  document.getElementById('modal-title').textContent = title;
  document.getElementById('modal-body').innerHTML = html;
  document.getElementById('modal-backdrop').classList.remove('hidden');
}
function closeModal() {
  document.getElementById('modal-backdrop').classList.add('hidden');
}

function initShell() {
  document.getElementById('modal-close').onclick = closeModal;
  document.getElementById('modal-backdrop').onclick = e => { if (e.target.id === 'modal-backdrop') closeModal(); };

  document.getElementById('toggle-pass-btn').onclick = () => {
    const p = document.getElementById('login-pass');
    p.type = p.type === 'password' ? 'text' : 'password';
  };

  const toggleLang = () => {
    state.lang = state.lang === 'en' ? 'tr' : 'en';
    applyStaticTranslations();
    if (state.user) renderPage();
  };
  document.getElementById('login-lang-btn').onclick = toggleLang;
  document.getElementById('btn-lang').onclick = toggleLang;

  document.getElementById('btn-currency').onclick = () => {
    state.currency = state.currency === 'TRY' ? 'USD' : 'TRY';
    applyStaticTranslations();
    if (state.user) renderPage();
  };

  const themeMenu = document.getElementById('theme-menu');
  document.getElementById('btn-theme').onclick = e => {
    e.stopPropagation();
    themeMenu.classList.toggle('hidden');
  };
  document.addEventListener('click', () => themeMenu.classList.add('hidden'));
  themeMenu.querySelectorAll('[data-set-theme]').forEach(btn => {
    btn.onclick = () => {
      state.theme = btn.dataset.setTheme;
      document.documentElement.setAttribute('data-theme', state.theme);
      themeMenu.classList.add('hidden');
    };
  });
  document.getElementById('btn-toggle-dark').onclick = () => {
    state.mode = state.mode === 'dark' ? 'light' : 'dark';
    document.documentElement.setAttribute('data-mode', state.mode);
    themeMenu.classList.add('hidden');
  };

  document.getElementById('btn-fullscreen').onclick = () => {
    if (!document.fullscreenElement) document.documentElement.requestFullscreen().catch(() => {});
    else document.exitFullscreen().catch(() => {});
  };

  document.getElementById('btn-logout').onclick = () => {
    state.user = null;
    if (state.carouselTimer) clearInterval(state.carouselTimer);
    document.getElementById('app-shell').classList.add('hidden');
    document.getElementById('login-view').classList.remove('hidden');
  };

  document.querySelectorAll('.nav-item').forEach(btn => {
    btn.onclick = () => navigateTo(btn.dataset.page);
  });

  document.getElementById('login-form').onsubmit = async e => {
    e.preventDefault();
    const err = document.getElementById('login-error');
    err.classList.add('hidden');
    try {
      const user = await api('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({
          username: document.getElementById('login-user').value.trim(),
          password: document.getElementById('login-pass').value
        })
      });
      state.user = user;
      document.getElementById('user-pill').textContent = `${user.fullName} · ${user.role}`;
      document.getElementById('nav-users').classList.toggle('hidden', user.role !== 'Admin');
      document.getElementById('login-view').classList.add('hidden');
      document.getElementById('app-shell').classList.remove('hidden');
      state.lookups = await api('/api/lookups');
      navigateTo('dashboard');
    } catch {
      err.textContent = t('Login_Invalid');
      err.classList.remove('hidden');
      const card = document.querySelector('.login-card');
      card.classList.remove('shake'); void card.offsetWidth; card.classList.add('shake');
    }
  };

  applyStaticTranslations();
}

function navigateTo(page) {
  state.page = page;
  document.querySelectorAll('.nav-item').forEach(b => b.classList.toggle('active', b.dataset.page === page));
  updateNavIndicator();
  applyStaticTranslations();
  if (state.carouselTimer) { clearInterval(state.carouselTimer); state.carouselTimer = null; }
  renderPage();
}

async function renderPage() {
  const host = document.getElementById('page-container');
  host.style.animation = 'none'; void host.offsetWidth; host.style.animation = '';
  try {
    switch (state.page) {
      case 'dashboard': await renderDashboard(host); break;
      case 'fleet': await renderFleet(host); break;
      case 'new_rental': await renderWizard(host); break;
      case 'returns': await renderReturns(host); break;
      case 'reservations': await renderReservations(host); break;
      case 'customers': await renderCustomers(host); break;
      case 'payments': await renderPayments(host); break;
      case 'maintenance': await renderMaintenance(host); break;
      case 'lookups': await renderLookups(host); break;
      case 'users': await renderUsers(host); break;
      case 'ai': renderAi(host); break;
      case 'reports': await renderReports(host); break;
    }
  } catch (ex) {
    host.innerHTML = `<div class="error-banner">${ex.message}</div>`;
  }
}

// ---------------- 1. DASHBOARD ----------------
async function renderDashboard(host) {
  const data = await api('/api/dashboard');
  const s = data.summary;
  const maxRev = Math.max(1, ...s.monthlyRevenue.map(x => x.revenue));
  const slide = SLIDES[state.carouselIndex];

  host.innerHTML = `
    <div class="hero-banner">
      <img src="/images/hero_dashboard_carbon.jpg" alt="Hero" />
      <div class="hero-scrim"></div>
      <div class="hero-shimmer"></div>
      <div class="hero-content">
        <h1>${state.lang === 'tr' ? `Hoş geldiniz, ${state.user.fullName}` : `Welcome back, ${state.user.fullName}`}</h1>
        <p>${state.lang === 'tr' ? 'Filo, kiralamalar ve gelirlerinizin canlı özeti' : 'Live overview of your fleet, rentals and revenue'}</p>
        <div class="hero-cta">
          <button class="btn btn-primary btn-pill" id="hero-fleet">${t('Menu_Fleet')}</button>
          <button class="btn btn-ghost btn-pill" id="hero-rental">${t('Menu_NewRental')}</button>
        </div>
      </div>
    </div>

    <div class="kpi-grid">
      ${kpiCard(t('TotalFleet'), s.totalVehicles, 100, '#C8102E')}
      ${kpiCard(t('Available'), s.availableVehicles, (s.availableVehicles / Math.max(1, s.totalVehicles)) * 100, '#10B981')}
      ${kpiCard(t('Rented'), s.rentedVehicles, (s.rentedVehicles / Math.max(1, s.totalVehicles)) * 100, '#3B82F6')}
      ${kpiCard(t('MonthRevenue'), fmtMoney(s.monthRevenue), 85, '#E11D48')}
      ${kpiCard(t('Overdue'), s.overdueRentalsCount, Math.min(100, s.overdueRentalsCount * 20), '#EF4444')}
    </div>

    <div class="dash-bottom">
      <div class="panel-card carbon-bg showroom-card">
        <div>
          <div class="showroom-tag">${t('ShowroomTitle')}</div>
          <h2 class="showroom-name" id="sr-name">${slide.name}</h2>
          <div class="showroom-meta" id="sr-meta">${slide.meta}</div>
          <div class="showroom-price" id="sr-price">${fmtMoney(slide.price)} ${t('PerDay')}</div>
          <div class="showroom-controls">
            <button class="btn btn-secondary btn-sm" id="sr-prev">◀</button>
            <button class="btn btn-secondary btn-sm" id="sr-next">▶</button>
            <button class="btn btn-primary btn-sm" id="sr-browse">${t('Menu_Fleet')}</button>
          </div>
        </div>
        <div class="showroom-img-wrap">
          <img id="sr-img" src="${slide.img}" alt="${slide.name}" />
        </div>
      </div>

      <div class="panel-card">
        <div class="showroom-tag">${t('RevChartTitle')}</div>
        <div class="bar-chart">
          ${s.monthlyRevenue.map(pt => `
            <div class="bar-col">
              <div class="bar-val">${fmtMoney(pt.revenue)}</div>
              <div class="bar-rect" style="height:${Math.max(8, Math.round((pt.revenue / maxRev) * 160))}px"></div>
              <div class="bar-lbl">${pt.monthLabel}</div>
            </div>`).join('')}
        </div>
      </div>
    </div>
  `;

  document.getElementById('hero-fleet').onclick = () => navigateTo('fleet');
  document.getElementById('hero-rental').onclick = () => navigateTo('new_rental');
  document.getElementById('sr-browse').onclick = () => navigateTo('fleet');

  const updateSlide = delta => {
    state.carouselIndex = (state.carouselIndex + delta + SLIDES.length) % SLIDES.length;
    const sl = SLIDES[state.carouselIndex];
    const img = document.getElementById('sr-img');
    if (!img) return;
    img.style.opacity = '0.2';
    setTimeout(() => {
      img.src = sl.img;
      document.getElementById('sr-name').textContent = sl.name;
      document.getElementById('sr-meta').textContent = sl.meta;
      document.getElementById('sr-price').textContent = `${fmtMoney(sl.price)} ${t('PerDay')}`;
      img.style.opacity = '1';
    }, 150);
  };
  document.getElementById('sr-prev').onclick = () => updateSlide(-1);
  document.getElementById('sr-next').onclick = () => updateSlide(+1);
  state.carouselTimer = setInterval(() => updateSlide(+1), 4500);
}

function kpiCard(title, val, pct, color) {
  return `<div class="kpi-card">
    <div class="kpi-title">${title}</div>
    <div class="kpi-value">${val}</div>
    <div class="kpi-bar"><div class="kpi-bar-fill" style="width:${Math.max(6, Math.round(pct))}%;background:${color}"></div></div>
  </div>`;
}

// ---------------- 2. FLEET & VEHICLES (3 CARS PER ROW) ----------------
async function renderFleet(host) {
  state.vehicles = await api('/api/vehicles');
  const f = state.fleetFilter;
  const brands = ['ALL', ...new Set(state.vehicles.map(v => v.brandName))].sort((a, b) => a === 'ALL' ? -1 : b === 'ALL' ? 1 : a.localeCompare(b));
  const cats = ['ALL', 'Economy', 'Compact', 'SUV', 'Luxury', 'Van'];

  const filtered = state.vehicles.filter(v => {
    if (f.category !== 'ALL' && v.categoryName !== f.category) return false;
    if (f.brand !== 'ALL' && v.brandName !== f.brand) return false;
    if (f.autoOnly && v.transmission !== 'Automatic') return false;
    if (f.availOnly && v.status !== 'Available') return false;
    if (f.maxPrice && v.dailyPrice > f.maxPrice) return false;
    if (f.city && !v.branchCity.toLowerCase().includes(f.city.toLowerCase())) return false;
    if (f.query && !f.maxPrice && !f.city) {
      const q = f.query.toLowerCase();
      if (!(`${v.plate} ${v.fullTitle} ${v.branchName}`.toLowerCase().includes(q))) return false;
    }
    return true;
  });

  host.innerHTML = `
    <div class="page-header">
      <div>
        <h1>${t('Menu_Fleet')}</h1>
        <p>${filtered.length} / ${state.vehicles.length} ${state.lang === 'tr' ? 'araç listeleniyor' : 'vehicles shown'}</p>
      </div>
      <div class="toolbar-right">
        <button class="btn btn-primary" id="fleet-add">${t('Btn_Add')}</button>
        <button class="chip ${f.view === 'cards' ? 'active' : ''}" id="view-cards">▦ ${t('Cards')}</button>
        <button class="chip ${f.view === 'table' ? 'active' : ''}" id="view-table">☰ ${t('Table')}</button>
      </div>
    </div>

    <div class="filter-stack">
      <div class="filter-row">
        <div class="chip-group">
          ${cats.map(c => `<button class="chip ${f.category === c ? 'active' : ''}" data-cat="${c}">${c === 'ALL' ? t('All') : c}</button>`).join('')}
        </div>
        <div class="chip-group">
          <button class="chip ${f.autoOnly ? 'active' : ''}" id="flt-auto">${t('AutoOnly')}</button>
          <button class="chip ${f.availOnly ? 'active' : ''}" id="flt-avail">${t('AvailOnly')}</button>
        </div>
      </div>
      <div class="chip-group">
        ${brands.map(b => `<button class="chip ${f.brand === b ? 'active' : ''}" data-brand="${b}">${b === 'ALL' ? t('All') : b}</button>`).join('')}
      </div>
      <div class="search-row">
        <input id="fleet-search" class="input" placeholder="${state.lang === 'tr' ? 'Plaka, marka, model veya doğal dil (örn: Antalya otomatik 3500 TL altı)...' : 'Search plate, brand, model, or AI query (e.g. SUV automatic under 3500)...'}" value="${f.query}" />
        <button class="btn btn-primary" id="fleet-ai-btn">${t('AiSearch')}</button>
      </div>
    </div>

    ${f.view === 'cards' ? `
      <div class="fleet-grid">
        ${filtered.map(v => `
          <div class="car-card">
            <div class="car-card-top">
              <div>
                <div class="car-title">${v.fullTitle}</div>
                <div class="car-sub">${v.year} ${v.categoryName} · ${v.plate}</div>
              </div>
              <span class="badge badge-${v.status}">${v.status}</span>
            </div>
            <div class="car-img-frame">
              <img src="${v.imageUrl}" alt="${v.fullTitle}" loading="lazy" />
            </div>
            <div class="car-specs">
              ${v.seats} seats · ${v.luggageCount} bags · ${v.transmission} · ${v.fuelType}<br/>
              ${v.branchName}
            </div>
            <div class="car-footer">
              <div class="car-price">${fmtMoney(v.dailyPrice)} <span class="muted" style="font-size:13px">${t('PerDay')}</span></div>
              <div class="car-actions-mini">
                <button class="btn btn-danger btn-sm" data-del-veh="${v.id}" title="${t('Btn_Delete')}">🗑</button>
                <button class="btn btn-primary btn-sm" data-rent-veh="${v.id}">${t('Btn_Rent')}</button>
              </div>
            </div>
          </div>`).join('')}
      </div>
    ` : `
      <div class="table-wrap">
        <table class="data-table">
          <thead><tr><th>Plate</th><th>Vehicle</th><th>Category</th><th>Branch</th><th>Year</th><th>Fuel</th><th>Trans.</th><th>Mileage</th><th>Daily Rate</th><th>Status</th><th></th></tr></thead>
          <tbody>
            ${filtered.map(v => `
              <tr>
                <td><b>${v.plate}</b></td><td>${v.fullTitle}</td><td>${v.categoryName}</td><td>${v.branchName}</td>
                <td>${v.year}</td><td>${v.fuelType}</td><td>${v.transmission}</td><td>${v.mileage.toLocaleString()} km</td>
                <td><b>${fmtMoney(v.dailyPrice)}</b></td><td><span class="badge badge-${v.status}">${v.status}</span></td>
                <td><button class="btn btn-primary btn-sm" data-rent-veh="${v.id}">${t('Btn_Rent')}</button></td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>
    `}
  `;

  host.querySelectorAll('[data-cat]').forEach(b => b.onclick = () => { f.category = b.dataset.cat; f.maxPrice = null; f.city = null; renderFleet(host); });
  host.querySelectorAll('[data-brand]').forEach(b => b.onclick = () => { f.brand = b.dataset.brand; renderFleet(host); });
  document.getElementById('flt-auto').onclick = () => { f.autoOnly = !f.autoOnly; renderFleet(host); };
  document.getElementById('flt-avail').onclick = () => { f.availOnly = !f.availOnly; renderFleet(host); };
  document.getElementById('view-cards').onclick = () => { f.view = 'cards'; renderFleet(host); };
  document.getElementById('view-table').onclick = () => { f.view = 'table'; renderFleet(host); };

  const searchInput = document.getElementById('fleet-search');
  searchInput.oninput = () => { f.query = searchInput.value; f.maxPrice = null; f.city = null; renderFleet(host); document.getElementById('fleet-search').focus(); };
  document.getElementById('fleet-ai-btn').onclick = async () => {
    const q = searchInput.value.trim();
    if (!q) return;
    const res = await api('/api/ai/search', { method: 'POST', body: JSON.stringify({ query: q }) });
    f.category = res.category || 'ALL';
    f.autoOnly = res.transmission === 'Automatic';
    f.maxPrice = res.maxDailyPrice;
    f.city = res.city;
    toast(`✨ AI Filter applied (${res.providerUsed})`);
    renderFleet(host);
  };

  host.querySelectorAll('[data-rent-veh]').forEach(b => b.onclick = () => {
    const v = state.vehicles.find(x => x.id === Number(b.dataset.rentVeh));
    if (v) { state.wizard.vehicle = v; state.wizard.step = 2; navigateTo('new_rental'); }
  });
  host.querySelectorAll('[data-del-veh]').forEach(b => b.onclick = async () => {
    if (!confirm('Delete this vehicle?')) return;
    try { await api(`/api/vehicles/${b.dataset.delVeh}`, { method: 'DELETE' }); toast('Vehicle deleted'); renderFleet(host); }
    catch (ex) { toast(ex.message); }
  });

  document.getElementById('fleet-add').onclick = () => openVehicleModal(host);
}

function openVehicleModal(host) {
  const lk = state.lookups;
  openModal(state.lang === 'tr' ? 'Yeni Araç Ekle' : 'Add Vehicle', `
    <form id="veh-form">
      <div class="form-grid-2">
        <div><label class="field-label">Plate</label><input name="plate" class="input" placeholder="34DNV999" required /></div>
        <div><label class="field-label">Model</label><select name="carModelId" class="input">${lk.models.map(m => `<option value="${m.id}">${m.brandName} ${m.name}</option>`).join('')}</select></div>
        <div><label class="field-label">Category</label><select name="categoryId" class="input">${lk.categories.map(c => `<option value="${c.id}">${c.name}</option>`).join('')}</select></div>
        <div><label class="field-label">Branch</label><select name="branchId" class="input">${lk.branches.map(b => `<option value="${b.id}">${b.name}</option>`).join('')}</select></div>
        <div><label class="field-label">Year</label><input name="year" type="number" class="input" value="2025" /></div>
        <div><label class="field-label">Color</label><input name="color" class="input" value="Black" /></div>
        <div><label class="field-label">Fuel</label><select name="fuelType" class="input"><option>Gasoline</option><option>Diesel</option><option>Hybrid</option><option>Electric</option></select></div>
        <div><label class="field-label">Transmission</label><select name="transmission" class="input"><option>Automatic</option><option>Manual</option></select></div>
        <div><label class="field-label">Daily Price (TRY)</label><input name="dailyPrice" type="number" class="input" value="2500" /></div>
        <div><label class="field-label">Mileage</label><input name="mileage" type="number" class="input" value="5000" /></div>
      </div>
      <div style="margin-top:16px;text-align:right"><button class="btn btn-primary" type="submit">${t('Btn_Save')}</button></div>
    </form>
  `);
  document.getElementById('veh-form').onsubmit = async e => {
    e.preventDefault();
    const fd = new FormData(e.target);
    try {
      await api('/api/vehicles', {
        method: 'POST',
        body: JSON.stringify({
          id: 0, plate: fd.get('plate'), carModelId: +fd.get('carModelId'), categoryId: +fd.get('categoryId'),
          branchId: +fd.get('branchId'), year: +fd.get('year'), color: fd.get('color'),
          fuelType: fd.get('fuelType'), transmission: fd.get('transmission'), seats: 5, luggageCount: 4,
          mileage: +fd.get('mileage'), dailyPrice: +fd.get('dailyPrice'), status: 'Available'
        })
      });
      closeModal(); toast('Vehicle saved!'); renderFleet(host);
    } catch (ex) { toast(ex.message); }
  };
}

// ---------------- 3. 5-STEP NEW RENTAL WIZARD ----------------
async function renderWizard(host) {
  if (!state.lookups) state.lookups = await api('/api/lookups');
  const w = state.wizard;
  if (!w.branchId && state.lookups.branches.length) w.branchId = state.lookups.branches[0].id;
  if (w.step === 1) state.vehicles = await api(`/api/vehicles/available?start=${w.pickup}&end=${w.ret}&branchId=${w.branchId}`);
  if (w.step === 2) state.customers = await api('/api/customers');
  if (w.vehicle) {
    w.quote = await api('/api/rentals/quote', {
      method: 'POST',
      body: JSON.stringify({ vehicleId: w.vehicle.id, customerId: w.customer?.id || null, pickupDate: w.pickup, plannedReturnDate: w.ret, extraServiceIds: w.extras })
    });
  }

  const steps = state.lang === 'tr'
    ? ['1. Tarih & Şube', '2. Araç Seç', '3. Müşteri', '4. Ekstralar', '5. Onayla']
    : ['1. Dates & Branch', '2. Vehicle', '3. Customer', '4. Extras', '5. Confirm'];

  let stepBody = '';
  if (w.step === 0) {
    stepBody = `<div class="panel-card form-grid-2">
      <div><label class="field-label">Pickup Date</label><input id="w-pickup" type="date" class="input" value="${w.pickup}" /></div>
      <div><label class="field-label">Return Date</label><input id="w-ret" type="date" class="input" value="${w.ret}" /></div>
      <div><label class="field-label">Branch</label><select id="w-branch" class="input">${state.lookups.branches.map(b => `<option value="${b.id}" ${b.id === w.branchId ? 'selected' : ''}>${b.name}</option>`).join('')}</select></div>
      <div><label class="field-label">Fuel Out (%)</label><input id="w-fuel" type="number" min="0" max="100" class="input" value="${w.fuelOut}" /></div>
    </div>`;
  } else if (w.step === 1) {
    stepBody = `<div class="table-wrap"><table class="data-table"><thead><tr><th>Plate</th><th>Vehicle</th><th>Category</th><th>Trans.</th><th>Daily Rate</th></tr></thead><tbody>
      ${state.vehicles.map(v => `<tr class="${w.vehicle?.id === v.id ? 'row-selected' : ''}" style="cursor:pointer" data-pick-v="${v.id}">
        <td><b>${v.plate}</b></td><td>${v.fullTitle}</td><td>${v.categoryName}</td><td>${v.transmission}</td><td><b>${fmtMoney(v.dailyPrice)}</b></td>
      </tr>`).join('')}</tbody></table></div>`;
  } else if (w.step === 2) {
    stepBody = `<div class="table-wrap"><table class="data-table"><thead><tr><th>Customer</th><th>Type</th><th>Age</th><th>License Yrs</th><th>Discount</th></tr></thead><tbody>
      ${state.customers.filter(c => !c.isBlacklisted).map(c => `<tr class="${w.customer?.id === c.id ? 'row-selected' : ''}" style="cursor:pointer" data-pick-c="${c.id}">
        <td><b>${c.displayName}</b></td><td>${c.type}</td><td>${c.age}</td><td>${c.licenseYears}</td><td>${c.discountRate > 0 ? '-15%' : '-'}</td>
      </tr>`).join('')}</tbody></table></div>`;
  } else if (w.step === 3) {
    stepBody = `<div class="panel-card">${state.lookups.extras.map(ex => `
      <label style="display:flex;align-items:center;gap:10px;padding:10px 0;border-bottom:1px solid var(--border);cursor:pointer">
        <input type="checkbox" data-ex="${ex.id}" ${w.extras.includes(ex.id) ? 'checked' : ''} />
        <b>${ex.name}</b> <span class="muted">(+${fmtMoney(ex.pricePerDay)} ${t('PerDay')})</span>
      </label>`).join('')}</div>`;
  } else {
    stepBody = `<div class="panel-card">
      <label class="field-label">Payment Method</label>
      <div class="chip-group" style="margin-bottom:16px">
        ${['Card', 'Cash', 'BankTransfer'].map(m => `<button class="chip ${w.payMethod === m ? 'active' : ''}" data-pay="${m}">${m}</button>`).join('')}
      </div>
      <p style="line-height:1.7">
        <b>Vehicle:</b> ${w.vehicle?.fullTitle} (${w.vehicle?.plate})<br/>
        <b>Customer:</b> ${w.customer?.displayName}<br/>
        <b>Dates:</b> ${w.pickup} → ${w.ret}<br/>
        <b>Total:</b> <span style="color:var(--primary-hover);font-size:20px;font-weight:700">${fmtMoney(w.quote?.totalAmount || 0)}</span>
      </p>
    </div>`;
  }

  host.innerHTML = `
    <div class="page-header"><div><h1>${t('Menu_NewRental')}</h1><p>${state.lang === 'tr' ? 'Strategy desenli canlı fiyatlandırma ile 5 adımlı kiralama' : '5-step rental flow with live Strategy pricing'}</p></div></div>
    <div class="stepper">${steps.map((lbl, i) => `<div class="step-pill ${i === w.step ? 'active' : i < w.step ? 'done' : ''}">${lbl}</div>`).join('')}</div>
    <div class="split-layout">
      <div>
        ${stepBody}
        <div class="toolbar" style="margin-top:16px">
          <button class="btn btn-secondary" id="w-back" ${w.step === 0 ? 'disabled' : ''}>← Back</button>
          <button class="btn btn-primary" id="w-next">${w.step === 4 ? '✓ Confirm Rental' : 'Next →'}</button>
        </div>
      </div>
      <div class="panel-card carbon-bg">
        ${w.vehicle ? `<div class="car-img-frame" style="margin-bottom:12px"><img src="${w.vehicle.imageUrl}" /></div>` : ''}
        <h3>${w.vehicle ? `${w.vehicle.fullTitle} (${w.vehicle.plate})` : 'No vehicle selected'}</h3>
        <p class="muted" style="font-size:12.5px;margin:4px 0 12px">${w.customer ? w.customer.displayName : '-'}</p>
        ${w.quote ? `
          <div style="color:var(--primary-hover);font-size:12px;font-weight:700;margin-bottom:8px">⚡ ${w.quote.strategyKey}</div>
          <div style="font-size:13px;line-height:1.7">
            ${w.quote.days} × ${fmtMoney(w.vehicle.dailyPrice)} = ${fmtMoney(w.quote.baseSubtotal)}<br/>
            ${w.quote.strategyAdjustment ? `Strategy: ${w.quote.strategyAdjustment > 0 ? '+' : '-'}${fmtMoney(Math.abs(w.quote.strategyAdjustment))}<br/>` : ''}
            ${w.quote.corporateDiscount ? `Corporate (-15%): -${fmtMoney(w.quote.corporateDiscount)}<br/>` : ''}
            ${w.quote.extrasTotal ? `Extras: +${fmtMoney(w.quote.extrasTotal)}<br/>` : ''}
          </div>
          <div style="font-family:'Barlow Condensed',sans-serif;font-size:32px;font-weight:700;color:var(--primary-hover);margin-top:14px;border-top:1px solid var(--border);padding-top:10px">${fmtMoney(w.quote.totalAmount)}</div>
        ` : `<div style="font-size:26px;font-weight:700">${fmtMoney(0)}</div>`}
      </div>
    </div>
  `;

  if (w.step === 0) {
    document.getElementById('w-pickup').onchange = e => w.pickup = e.target.value;
    document.getElementById('w-ret').onchange = e => w.ret = e.target.value;
    document.getElementById('w-branch').onchange = e => w.branchId = +e.target.value;
    document.getElementById('w-fuel').onchange = e => w.fuelOut = +e.target.value;
  }
  host.querySelectorAll('[data-pick-v]').forEach(tr => tr.onclick = () => { w.vehicle = state.vehicles.find(x => x.id === +tr.dataset.pickV); renderWizard(host); });
  host.querySelectorAll('[data-pick-c]').forEach(tr => tr.onclick = () => { w.customer = state.customers.find(x => x.id === +tr.dataset.pickC); renderWizard(host); });
  host.querySelectorAll('[data-ex]').forEach(cb => cb.onchange = () => {
    const id = +cb.dataset.ex;
    w.extras = cb.checked ? [...w.extras, id] : w.extras.filter(x => x !== id);
    renderWizard(host);
  });
  host.querySelectorAll('[data-pay]').forEach(b => b.onclick = () => { w.payMethod = b.dataset.pay; renderWizard(host); });

  document.getElementById('w-back').onclick = () => { if (w.step > 0) { w.step--; renderWizard(host); } };
  document.getElementById('w-next').onclick = async () => {
    if (w.step === 1 && !w.vehicle) return toast('Please select a vehicle');
    if (w.step === 2 && !w.customer) return toast('Please select a customer');
    if (w.step < 4) { w.step++; return renderWizard(host); }
    try {
      const r = await api('/api/rentals', {
        method: 'POST',
        body: JSON.stringify({
          customerId: w.customer.id, vehicleId: w.vehicle.id, userId: state.user.id,
          pickupDate: w.pickup, plannedReturnDate: w.ret, fuelOut: w.fuelOut,
          paymentMethod: w.payMethod, extraServiceIds: w.extras
        })
      });
      toast(`Rental #${r.id} created — ${fmtMoney(r.totalAmount)}`);
      w.step = 0; w.vehicle = null; w.customer = null; w.extras = []; w.quote = null;
      navigateTo('dashboard');
    } catch (ex) { toast(ex.message); }
  };
}

// ---------------- 4. VEHICLE RETURN ----------------
async function renderReturns(host) {
  const list = await api('/api/rentals/active');
  if (!state.returnSelected && list.length) state.returnSelected = list[0];
  if (state.returnSelected && !list.some(x => x.id === state.returnSelected.id)) state.returnSelected = list[0] || null;
  const sel = state.returnSelected;

  host.innerHTML = `
    <div class="page-header"><div><h1>${t('Menu_Returns')}</h1><p>${state.lang === 'tr' ? 'Gecikme ücreti (1.5x), yakıt farkı ve AI hasar özeti' : 'Late fee (1.5x), fuel charge & AI damage summary'}</p></div></div>
    <div class="split-layout">
      <div class="table-wrap">
        <table class="data-table">
          <thead><tr><th>Plate</th><th>Vehicle</th><th>Customer</th><th>Pickup</th><th>Planned Return</th><th>Status</th></tr></thead>
          <tbody>
            ${list.map(r => `<tr class="${r.isOverdue ? 'row-danger' : ''} ${sel?.id === r.id ? 'row-selected' : ''}" style="cursor:pointer" data-ret-id="${r.id}">
              <td><b>${r.plate}</b></td><td>${r.vehicleName}</td><td>${r.customerName}</td>
              <td>${fmtDate(r.pickupDate)}</td><td>${fmtDate(r.plannedReturnDate)}</td>
              <td><span class="badge badge-${r.status}">${r.status}</span></td>
            </tr>`).join('') || '<tr><td colspan="6" class="muted">No active rentals.</td></tr>'}
          </tbody>
        </table>
      </div>
      <div class="panel-card carbon-bg">
        ${sel ? `
          <div class="car-img-frame" style="margin-bottom:10px"><img src="${sel.imageUrl}" /></div>
          <h3>${sel.vehicleName} (${sel.plate})</h3>
          <div class="form-grid-2">
            <div><label class="field-label">Return Date</label><input id="ret-date" type="date" class="input" value="${todayStr(0)}" /></div>
            <div><label class="field-label">End Mileage</label><input id="ret-km" type="number" class="input" value="${sel.startKm + 250}" /></div>
          </div>
          <label class="field-label">Fuel In: <span id="ret-fuel-lbl">${sel.fuelOut}%</span></label>
          <input id="ret-fuel" type="range" min="0" max="100" value="${sel.fuelOut}" style="width:100%" />
          <div id="ret-fees" style="margin:10px 0;font-size:13px;font-weight:700;color:var(--primary-hover)"></div>
          <label class="field-label">Damage Notes</label>
          <textarea id="ret-notes" class="input" placeholder="Optional inspection notes..."></textarea>
          <div style="display:flex;gap:8px;margin-top:10px">
            <button class="btn btn-secondary btn-sm" id="ret-ai-btn">✨ AI Summary</button>
            <input id="ret-dmg-cost" type="number" class="input" style="height:34px" value="0" placeholder="Damage cost (TRY)" />
          </div>
          <div id="ret-ai-out" class="muted" style="font-size:12px;font-style:italic;margin:8px 0"></div>
          <button class="btn btn-primary btn-block btn-pill" id="ret-complete" style="margin-top:10px">Complete Return</button>
        ` : '<p class="muted">Select an active rental to process return.</p>'}
      </div>
    </div>
  `;

  host.querySelectorAll('[data-ret-id]').forEach(tr => tr.onclick = () => {
    state.returnSelected = list.find(x => x.id === +tr.dataset.retId);
    renderReturns(host);
  });

  if (sel) {
    let lastAi = '';
    const recalc = () => {
      const d = new Date(document.getElementById('ret-date').value);
      const planned = new Date(sel.plannedReturnDate);
      const extraDays = Math.max(0, Math.ceil((d - planned) / 86400000));
      const lateFee = extraDays * sel.dailyRate * 1.5;
      const fuelVal = +document.getElementById('ret-fuel').value;
      document.getElementById('ret-fuel-lbl').textContent = `${fuelVal}% (Out: ${sel.fuelOut}%)`;
      const fuelCharge = Math.max(0, sel.fuelOut - fuelVal) * 12;
      document.getElementById('ret-fees').textContent = `Late Fee (${extraDays}d): ${fmtMoney(lateFee)}  |  Fuel: ${fmtMoney(fuelCharge)}`;
    };
    recalc();
    document.getElementById('ret-date').onchange = recalc;
    document.getElementById('ret-fuel').oninput = recalc;

    document.getElementById('ret-ai-btn').onclick = async () => {
      const notes = document.getElementById('ret-notes').value.trim();
      if (!notes) return;
      const res = await api('/api/ai/damage', { method: 'POST', body: JSON.stringify({ notes, isTurkish: state.lang === 'tr' }) });
      lastAi = res.professionalSummary;
      document.getElementById('ret-ai-out').textContent = `[${res.severity}] ${res.professionalSummary}`;
      document.getElementById('ret-dmg-cost').value = res.suggestedCost;
    };

    document.getElementById('ret-complete').onclick = async () => {
      try {
        const res = await api(`/api/rentals/${sel.id}/return`, {
          method: 'POST',
          body: JSON.stringify({
            endKm: +document.getElementById('ret-km').value,
            fuelIn: +document.getElementById('ret-fuel').value,
            actualReturnDate: document.getElementById('ret-date').value,
            paymentMethod: 'Card',
            damageDescription: document.getElementById('ret-notes').value.trim() || null,
            damageCost: +document.getElementById('ret-dmg-cost').value || 0,
            aiDamageSummary: lastAi || null
          })
        });
        toast(`Return completed! Total: ${fmtMoney(res.totalAmount)}${res.maintenanceDue ? ' (⚠ Maintenance Due!)' : ''}`);
        state.returnSelected = null;
        renderReturns(host);
      } catch (ex) { toast(ex.message); }
    };
  }
}

// ---------------- 5. RESERVATIONS ----------------
async function renderReservations(host) {
  const list = await api('/api/reservations');
  host.innerHTML = `
    <div class="page-header">
      <div><h1>${t('Menu_Reservations')}</h1><p>${state.lang === 'tr' ? 'Yaklaşan araç rezervasyonları ve çakışma kontrolü' : 'Upcoming vehicle reservations with overlap protection'}</p></div>
      <button class="btn btn-primary" id="res-new">${t('Btn_Add')}</button>
    </div>
    <div class="table-wrap">
      <table class="data-table">
        <thead><tr><th>#</th><th>Customer</th><th>Vehicle</th><th>Branch</th><th>Start</th><th>End</th><th>Status</th><th></th></tr></thead>
        <tbody>
          ${list.map(r => `<tr>
            <td>#${r.id}</td><td><b>${r.customerName}</b></td><td>${r.vehicleName} (${r.plate})</td><td>${r.pickupBranch}</td>
            <td>${fmtDate(r.startDate)}</td><td>${fmtDate(r.endDate)}</td>
            <td><span class="badge badge-${r.status}">${r.status}</span></td>
            <td>${r.status !== 'Cancelled' ? `<button class="btn btn-danger btn-sm" data-cancel-res="${r.id}">Cancel</button>` : ''}</td>
          </tr>`).join('')}
        </tbody>
      </table>
    </div>
  `;
  host.querySelectorAll('[data-cancel-res]').forEach(b => b.onclick = async () => {
    await api(`/api/reservations/${b.dataset.cancelRes}/cancel`, { method: 'POST' });
    toast('Reservation cancelled'); renderReservations(host);
  });
  document.getElementById('res-new').onclick = async () => {
    const [custs, vehs] = await Promise.all([api('/api/customers'), api('/api/vehicles')]);
    openModal('New Reservation', `
      <form id="res-form">
        <label class="field-label">Customer</label><select name="customerId" class="input">${custs.filter(c => !c.isBlacklisted).map(c => `<option value="${c.id}">${c.displayName}</option>`).join('')}</select>
        <label class="field-label">Vehicle</label><select name="vehicleId" class="input">${vehs.map(v => `<option value="${v.id}">${v.fullTitle} (${v.plate})</option>`).join('')}</select>
        <div class="form-grid-2">
          <div><label class="field-label">Start Date</label><input name="startDate" type="date" class="input" value="${todayStr(1)}" /></div>
          <div><label class="field-label">End Date</label><input name="endDate" type="date" class="input" value="${todayStr(4)}" /></div>
        </div>
        <div style="margin-top:16px;text-align:right"><button class="btn btn-primary" type="submit">${t('Btn_Save')}</button></div>
      </form>
    `);
    document.getElementById('res-form').onsubmit = async e => {
      e.preventDefault();
      const fd = new FormData(e.target);
      const bid = state.lookups.branches[0].id;
      try {
        await api('/api/reservations', { method: 'POST', body: JSON.stringify({ customerId: +fd.get('customerId'), vehicleId: +fd.get('vehicleId'), pickupBranchId: bid, returnBranchId: bid, startDate: fd.get('startDate'), endDate: fd.get('endDate') }) });
        closeModal(); toast('Reservation created!'); renderReservations(host);
      } catch (ex) { toast(ex.message); }
    };
  };
}

// ---------------- 6. CUSTOMERS ----------------
async function renderCustomers(host) {
  const list = await api('/api/customers');
  host.innerHTML = `
    <div class="page-header">
      <div><h1>${t('Menu_Customers')}</h1><p>${list.length} customers (Individual & Corporate)</p></div>
      <button class="btn btn-primary" id="cust-add">${t('Btn_Add')}</button>
    </div>
    <div class="table-wrap">
      <table class="data-table">
        <thead><tr><th>Type</th><th>Name</th><th>ID / Passport</th><th>Phone</th><th>Age</th><th>Lic. Yrs</th><th>Rentals</th><th>Total Spent</th><th>Status</th><th></th></tr></thead>
        <tbody>
          ${list.map(c => `<tr class="${c.isBlacklisted ? 'row-danger' : ''}">
            <td>${c.type}</td><td><b>${c.displayName}</b></td><td>${c.nationalIdOrPassport}</td><td>${c.phone}</td>
            <td>${c.age}</td><td>${c.licenseYears}</td><td>${c.rentalCount}</td><td><b>${fmtMoney(c.totalSpent)}</b></td>
            <td>${c.isBlacklisted ? '<span class="badge badge-Blacklisted">Blacklisted</span>' : '<span class="badge badge-Available">Active</span>'}</td>
            <td><button class="btn btn-secondary btn-sm" data-bl="${c.id}" data-blv="${!c.isBlacklisted}">${c.isBlacklisted ? 'Unblock' : 'Blacklist'}</button></td>
          </tr>`).join('')}
        </tbody>
      </table>
    </div>
  `;
  host.querySelectorAll('[data-bl]').forEach(b => b.onclick = async () => {
    await api(`/api/customers/${b.dataset.bl}/blacklist`, { method: 'POST', body: JSON.stringify({ isBlacklisted: b.dataset.blv === 'true' }) });
    toast('Customer updated'); renderCustomers(host);
  });
  document.getElementById('cust-add').onclick = () => {
    openModal('Add Customer', `
      <form id="cust-form">
        <div class="form-grid-2">
          <div><label class="field-label">Type</label><select name="type" class="input"><option>Individual</option><option>Corporate</option></select></div>
          <div><label class="field-label">Company (if Corporate)</label><input name="companyName" class="input" /></div>
          <div><label class="field-label">First Name</label><input name="firstName" class="input" required /></div>
          <div><label class="field-label">Last Name</label><input name="lastName" class="input" required /></div>
          <div><label class="field-label">ID / Passport</label><input name="nationalIdOrPassport" class="input" required /></div>
          <div><label class="field-label">Phone</label><input name="phone" class="input" required /></div>
          <div><label class="field-label">Email</label><input name="email" type="email" class="input" required /></div>
          <div><label class="field-label">License No</label><input name="licenseNumber" class="input" required /></div>
          <div><label class="field-label">Birth Date</label><input name="birthDate" type="date" class="input" value="1995-05-10" /></div>
          <div><label class="field-label">License Issue Date</label><input name="licenseIssueDate" type="date" class="input" value="2018-06-01" /></div>
        </div>
        <div style="margin-top:16px;text-align:right"><button class="btn btn-primary" type="submit">${t('Btn_Save')}</button></div>
      </form>
    `);
    document.getElementById('cust-form').onsubmit = async e => {
      e.preventDefault();
      const fd = new FormData(e.target);
      try {
        await api('/api/customers', { method: 'POST', body: JSON.stringify({ id: 0, type: fd.get('type'), companyName: fd.get('companyName'), taxNumber: '9999999999', firstName: fd.get('firstName'), lastName: fd.get('lastName'), nationalIdOrPassport: fd.get('nationalIdOrPassport'), phone: fd.get('phone'), email: fd.get('email'), licenseNumber: fd.get('licenseNumber'), birthDate: fd.get('birthDate'), licenseIssueDate: fd.get('licenseIssueDate'), isBlacklisted: false }) });
        closeModal(); toast('Customer added!'); renderCustomers(host);
      } catch (ex) { toast(ex.message); }
    };
  };
}

// ---------------- 7. PAYMENTS ----------------
async function renderPayments(host) {
  const list = await api('/api/payments');
  const sum = list.reduce((a, p) => a + p.amount, 0);
  host.innerHTML = `
    <div class="page-header"><div><h1>${t('Menu_Payments')}</h1><p>Σ Total: <b style="color:var(--primary-hover)">${fmtMoney(sum)}</b></p></div></div>
    <div class="table-wrap"><table class="data-table">
      <thead><tr><th>Date</th><th>Customer</th><th>Vehicle</th><th>Method</th><th>Type</th><th>Amount</th></tr></thead>
      <tbody>${list.map(p => `<tr><td>${fmtDate(p.date)}</td><td><b>${p.customerName}</b></td><td>${p.vehicleInfo}</td><td>${p.method}</td><td>${p.type}</td><td><b>${fmtMoney(p.amount)}</b></td></tr>`).join('')}</tbody>
    </table></div>
  `;
}

// ---------------- 8. MAINTENANCE ----------------
async function renderMaintenance(host) {
  const list = await api('/api/maintenance');
  host.innerHTML = `
    <div class="page-header">
      <div><h1>${t('Menu_Maintenance')}</h1><p>Workshop & periodic service logs</p></div>
      <button class="btn btn-primary" id="maint-add">${t('Btn_Add')}</button>
    </div>
    <div class="table-wrap"><table class="data-table">
      <thead><tr><th>Plate</th><th>Vehicle</th><th>Type</th><th>Description</th><th>Start</th><th>End</th><th>Km</th><th>Cost</th><th></th></tr></thead>
      <tbody>${list.map(m => `<tr>
        <td><b>${m.plate}</b></td><td>${m.vehicleName}</td><td>${m.type}</td><td>${m.description}</td>
        <td>${fmtDate(m.startDate)}</td><td>${fmtDate(m.endDate)}</td><td>${m.km.toLocaleString()}</td><td><b>${fmtMoney(m.cost)}</b></td>
        <td>${!m.endDate ? `<button class="btn btn-primary btn-sm" data-done-m="${m.id}">Complete</button>` : '<span class="badge badge-Completed">Done</span>'}</td>
      </tr>`).join('')}</tbody>
    </table></div>
  `;
  host.querySelectorAll('[data-done-m]').forEach(b => b.onclick = async () => {
    await api(`/api/maintenance/${b.dataset.doneM}/complete`, { method: 'POST' });
    toast('Maintenance completed'); renderMaintenance(host);
  });
  document.getElementById('maint-add').onclick = async () => {
    const vehs = await api('/api/vehicles');
    openModal('Start Maintenance', `
      <form id="m-form">
        <label class="field-label">Vehicle</label><select name="vehicleId" class="input">${vehs.map(v => `<option value="${v.id}">${v.fullTitle} (${v.plate})</option>`).join('')}</select>
        <label class="field-label">Type</label><input name="type" class="input" value="Periodic Service" required />
        <label class="field-label">Description</label><input name="description" class="input" />
        <label class="field-label">Cost (TRY)</label><input name="cost" type="number" class="input" value="4500" />
        <div style="margin-top:16px;text-align:right"><button class="btn btn-primary" type="submit">${t('Btn_Save')}</button></div>
      </form>
    `);
    document.getElementById('m-form').onsubmit = async e => {
      e.preventDefault();
      const fd = new FormData(e.target);
      await api('/api/maintenance', { method: 'POST', body: JSON.stringify({ vehicleId: +fd.get('vehicleId'), type: fd.get('type'), description: fd.get('description'), cost: +fd.get('cost') }) });
      closeModal(); toast('Maintenance started'); renderMaintenance(host);
    };
  };
}

// ---------------- 9. LOOKUPS ----------------
async function renderLookups(host) {
  state.lookups = await api('/api/lookups');
  const lk = state.lookups;
  host.innerHTML = `
    <div class="page-header"><div><h1>${t('Menu_Lookups')}</h1><p>Brands, Models, Categories, Branches & Extra Services</p></div></div>
    <div class="form-grid-2">
      <div class="panel-card"><h3>Categories</h3><table class="data-table" style="margin-top:10px"><thead><tr><th>Name</th><th>Base Rate</th><th>Deposit</th><th>Min Age</th></tr></thead><tbody>
        ${lk.categories.map(c => `<tr><td><b>${c.name}</b></td><td>${fmtMoney(c.baseDailyRate)}</td><td>${fmtMoney(c.depositAmount)}</td><td>${c.minDriverAge}+</td></tr>`).join('')}</tbody></table></div>
      <div class="panel-card"><h3>Extra Services</h3><table class="data-table" style="margin-top:10px"><thead><tr><th>Name</th><th>Daily Rate</th></tr></thead><tbody>
        ${lk.extras.map(e => `<tr><td><b>${e.name}</b></td><td>${fmtMoney(e.pricePerDay)}</td></tr>`).join('')}</tbody></table></div>
      <div class="panel-card"><h3>Branches</h3><table class="data-table" style="margin-top:10px"><thead><tr><th>Name</th><th>City</th><th>Phone</th></tr></thead><tbody>
        ${lk.branches.map(b => `<tr><td><b>${b.name}</b></td><td>${b.city}</td><td>${b.phone}</td></tr>`).join('')}</tbody></table></div>
      <div class="panel-card"><h3>Brands & Models (${lk.models.length})</h3><div class="chip-group" style="margin-top:10px">
        ${lk.models.map(m => `<span class="chip">${m.brandName} ${m.name}</span>`).join('')}</div></div>
    </div>
  `;
}

// ---------------- 10. USERS (ADMIN) ----------------
async function renderUsers(host) {
  const list = await api('/api/users');
  host.innerHTML = `
    <div class="page-header">
      <div><h1>${t('Menu_Users')}</h1><p>Role-based staff accounts</p></div>
      <button class="btn btn-primary" id="usr-add">${t('Btn_Add')}</button>
    </div>
    <div class="table-wrap"><table class="data-table">
      <thead><tr><th>Username</th><th>Full Name</th><th>Role</th><th>Status</th><th></th></tr></thead>
      <tbody>${list.map(u => `<tr>
        <td><b>${u.username}</b></td><td>${u.fullName}</td><td>${u.role}</td>
        <td><span class="badge ${u.isActive ? 'badge-Available' : 'badge-Cancelled'}">${u.isActive ? 'Active' : 'Disabled'}</span></td>
        <td>${u.id !== state.user.id ? `<button class="btn btn-secondary btn-sm" data-tog-u="${u.id}">Toggle Active</button>` : ''}</td>
      </tr>`).join('')}</tbody>
    </table></div>
  `;
  host.querySelectorAll('[data-tog-u]').forEach(b => b.onclick = async () => {
    await api(`/api/users/${b.dataset.togU}/toggle`, { method: 'POST' });
    toast('User updated'); renderUsers(host);
  });
  document.getElementById('usr-add').onclick = () => {
    openModal('Add User', `
      <form id="u-form">
        <label class="field-label">Username</label><input name="username" class="input" required />
        <label class="field-label">Full Name</label><input name="fullName" class="input" required />
        <label class="field-label">Password</label><input name="password" type="password" class="input" required />
        <label class="field-label">Role</label><select name="role" class="input"><option>Employee</option><option>Admin</option></select>
        <div style="margin-top:16px;text-align:right"><button class="btn btn-primary" type="submit">${t('Btn_Save')}</button></div>
      </form>
    `);
    document.getElementById('u-form').onsubmit = async e => {
      e.preventDefault();
      const fd = new FormData(e.target);
      try {
        await api('/api/users', { method: 'POST', body: JSON.stringify({ username: fd.get('username'), fullName: fd.get('fullName'), password: fd.get('password'), role: fd.get('role') }) });
        closeModal(); toast('User created'); renderUsers(host);
      } catch (ex) { toast(ex.message); }
    };
  };
}

// ---------------- 11. AI ASSISTANT ----------------
function renderAi(host) {
  const prompts = state.lang === 'tr'
    ? ['5 kişilik aile, Antalya, otomatik, 3500 TL altı', 'İstanbul\'da lüks Lamborghini veya BMW', 'En ekonomik müsait araçlar']
    : ['Family of 5, Antalya, automatic, under 3500 TL', 'Luxury Lamborghini or BMW in Istanbul', 'Most affordable economy cars available'];

  host.innerHTML = `
    <div class="page-header"><div><h1>${t('Menu_AiAssistant')}</h1><p>Gemini → Ollama → DriveNova Offline Smart Engine</p></div></div>
    <div class="chip-group" style="margin-bottom:12px">
      ${prompts.map(p => `<button class="chip" data-qp="${p}">${p}</button>`).join('')}
    </div>
    <div id="chat-feed" class="chat-feed">
      <div class="bubble bubble-ai">
        <div class="bubble-provider">✨ DriveNova AI</div>
        ${state.lang === 'tr' ? 'Merhaba! Bütçenizi, şehrinizi veya araç tercihinizi yazın, filomuzdan en uygun araçları önereyim.' : 'Hello! Tell me your budget, city, or preferred car type and I will recommend the best available vehicles.'}
      </div>
    </div>
    <div class="search-row">
      <input id="ai-input" class="input" placeholder="${state.lang === 'tr' ? 'Örn: Antalya için otomatik SUV...' : 'e.g. Automatic SUV in Antalya under 3500...'}" />
      <button class="btn btn-primary" id="ai-send">Ask AI →</button>
    </div>
  `;

  const feed = document.getElementById('chat-feed');
  const input = document.getElementById('ai-input');
  const send = async text => {
    const q = (text || input.value).trim();
    if (!q) return;
    input.value = '';
    feed.insertAdjacentHTML('beforeend', `<div class="bubble bubble-user">${q}</div>`);
    feed.scrollTop = feed.scrollHeight;
    try {
      const res = await api('/api/ai/chat', { method: 'POST', body: JSON.stringify({ message: q, isTurkish: state.lang === 'tr' }) });
      const carsHtml = res.vehicles?.length ? `<div class="mini-car-row">${res.vehicles.map(v => `
        <div class="mini-car">
          <img src="${v.imageUrl}" alt="${v.fullTitle}" />
          <b>${v.fullTitle}</b>
          <span style="color:var(--primary-hover);font-weight:700;font-size:13px">${fmtMoney(v.dailyPrice)} ${t('PerDay')}</span>
          <button class="btn btn-primary btn-sm" data-ai-rent="${v.id}">${t('Btn_Rent')}</button>
        </div>`).join('')}</div>` : '';
      feed.insertAdjacentHTML('beforeend', `<div class="bubble bubble-ai"><div class="bubble-provider">✨ ${res.providerUsed}</div>${res.replyText}${carsHtml}</div>`);
      feed.scrollTop = feed.scrollHeight;
      feed.querySelectorAll('[data-ai-rent]').forEach(b => b.onclick = () => {
        const v = res.vehicles.find(x => x.id === +b.dataset.aiRent);
        if (v) { state.wizard.vehicle = v; state.wizard.step = 2; navigateTo('new_rental'); }
      });
    } catch (ex) { toast(ex.message); }
  };

  document.getElementById('ai-send').onclick = () => send();
  input.onkeydown = e => { if (e.key === 'Enter') send(); };
  host.querySelectorAll('[data-qp]').forEach(b => b.onclick = () => send(b.dataset.qp));
}

// ---------------- 12. REPORTS (PRINTABLE / SAVE AS PDF) ----------------
async function renderReports(host) {
  const [rentals, dash, vehicles] = await Promise.all([api('/api/rentals'), api('/api/dashboard'), api('/api/vehicles')]);
  state.rentals = rentals;
  if (!state.reportRentalId && rentals.length) state.reportRentalId = rentals[0].id;
  const r = rentals.find(x => x.id === state.reportRentalId) || rentals[0];
  const tr = state.lang === 'tr';

  let sheetHtml = '';
  if (state.reportMode === 'contract' && r) {
    const days = Math.max(1, Math.ceil((new Date(r.actualReturnDate || r.plannedReturnDate) - new Date(r.pickupDate)) / 86400000));
    sheetHtml = `
      <div class="report-sheet">
        <div class="report-banner">
          <div><div class="brand-wordmark" style="color:#FFF">DRIVENOVA</div><div style="color:#E65068;font-size:12px;font-weight:700">${tr ? 'ARAÇ KİRALAMA SÖZLEŞMESİ VE FATURA' : 'RENTAL CONTRACT & OFFICIAL INVOICE'}</div></div>
          <div style="text-align:right;font-size:12.5px">Contract #DNV-${String(r.id).padStart(5, '0')}<br/>${new Date().toLocaleDateString()}</div>
        </div>
        <div class="report-body">
          <div class="report-grid-2">
            <div class="report-box"><h4>${tr ? 'MÜŞTERİ BİLGİLERİ' : 'CUSTOMER DETAILS'}</h4>
              <b>${r.customerName}</b><br/>ID: ${r.customerIdNo}<br/>Phone: ${r.customerPhone}<br/>License: ${r.customerLicense}
            </div>
            <div class="report-box"><h4>${tr ? 'ARAÇ BİLGİLERİ' : 'VEHICLE DETAILS'}</h4>
              <b>${r.vehicleName} (${r.vehicleYear})</b><br/>Plate: ${r.plate} | ${r.categoryName}<br/>Branch: ${r.branchName}<br/>${fmtDate(r.pickupDate)} → ${fmtDate(r.actualReturnDate || r.plannedReturnDate)}
            </div>
          </div>
          <table class="report-table">
            <thead><tr><th>Description</th><th>Qty / Detail</th><th style="text-align:right">Amount</th></tr></thead>
            <tbody>
              <tr><td>Vehicle Rental (${r.vehicleName} — ${r.plate})</td><td>${days} × ${fmtMoney(r.dailyRate)}</td><td style="text-align:right">${fmtMoney(r.dailyRate * days)}</td></tr>
              <tr><td>Extra Services</td><td>${r.extrasTotal > 0 ? 'Included' : '-'}</td><td style="text-align:right">${fmtMoney(r.extrasTotal)}</td></tr>
              <tr><td>Late Return / Fees</td><td>${r.lateFee > 0 ? 'Applied' : '-'}</td><td style="text-align:right">${fmtMoney(r.lateFee)}</td></tr>
              <tr class="total-row"><td>GRAND TOTAL (${state.currency})</td><td>Status: ${r.status}</td><td style="text-align:right">${fmtMoney(r.totalAmount)}</td></tr>
            </tbody>
          </table>
          <div style="display:flex;justify-content:space-between;margin-top:46px;font-size:13px;font-weight:700">
            <div>CUSTOMER SIGNATURE<br/><br/><br/>_______________________<br/>${r.customerName}</div>
            <div style="text-align:right">AUTHORIZED AGENT<br/><br/><br/>_______________________<br/>${r.agentName}</div>
          </div>
        </div>
      </div>`;
  } else {
    const s = dash.summary;
    const total6m = s.monthlyRevenue.reduce((a, x) => a + x.revenue, 0);
    sheetHtml = `
      <div class="report-sheet">
        <div class="report-banner">
          <div><div class="brand-wordmark" style="color:#FFF">DRIVENOVA</div><div style="color:#E65068;font-size:12px;font-weight:700">${tr ? 'FİLO VE AYLIK GELİR ÖZET RAPORU' : 'EXECUTIVE FLEET & MONTHLY REVENUE REPORT'}</div></div>
          <div style="text-align:right;font-size:12.5px">Currency: ${state.currency}<br/>${new Date().toLocaleDateString()}</div>
        </div>
        <div class="report-body">
          <div class="report-grid-2">
            <div class="report-box"><h4>FLEET STATUS</h4>Total: <b>${s.totalVehicles}</b> | Available: <b>${s.availableVehicles}</b> | Rented: <b>${s.rentedVehicles}</b></div>
            <div class="report-box"><h4>THIS MONTH REVENUE</h4><div style="font-size:24px;font-weight:800;color:#C8102E">${fmtMoney(s.monthRevenue)}</div></div>
          </div>
          <table class="report-table">
            <thead><tr><th>Month</th><th style="text-align:right">Revenue (${state.currency})</th></tr></thead>
            <tbody>
              ${s.monthlyRevenue.map(pt => `<tr><td>${pt.monthLabel}</td><td style="text-align:right">${fmtMoney(pt.revenue)}</td></tr>`).join('')}
              <tr class="total-row"><td>6-MONTH GRAND TOTAL</td><td style="text-align:right">${fmtMoney(total6m)}</td></tr>
            </tbody>
          </table>
        </div>
      </div>`;
  }

  host.innerHTML = `
    <div class="page-header"><div><h1>${t('Menu_Reports')}</h1><p>${tr ? 'Sözleşme ve aylık gelir raporlarını yazdırın veya PDF olarak kaydedin' : 'Preview, print, or save official contracts & monthly reports as PDF'}</p></div></div>
    <div class="toolbar">
      <div class="toolbar-left">
        <button class="chip ${state.reportMode === 'contract' ? 'active' : ''}" id="rep-contract">${tr ? 'Kiralama Sözleşmesi' : 'Rental Contract / Invoice'}</button>
        <button class="chip ${state.reportMode === 'monthly' ? 'active' : ''}" id="rep-monthly">${tr ? 'Aylık Gelir & Filo' : 'Monthly Revenue & Fleet'}</button>
        ${state.reportMode === 'contract' ? `<select id="rep-rental-sel" class="input" style="width:320px;height:34px">${rentals.map(x => `<option value="${x.id}" ${x.id === state.reportRentalId ? 'selected' : ''}>#${x.id} · ${x.plate} · ${x.customerName}</option>`).join('')}</select>` : ''}
      </div>
      <div class="toolbar-right">
        <button class="btn btn-primary" id="rep-print">🖨️ Print / Save PDF</button>
      </div>
    </div>
    ${sheetHtml}
  `;

  document.getElementById('rep-contract').onclick = () => { state.reportMode = 'contract'; renderReports(host); };
  document.getElementById('rep-monthly').onclick = () => { state.reportMode = 'monthly'; renderReports(host); };
  const selEl = document.getElementById('rep-rental-sel');
  if (selEl) selEl.onchange = () => { state.reportRentalId = +selEl.value; renderReports(host); };
  document.getElementById('rep-print').onclick = () => window.print();
}

window.addEventListener('DOMContentLoaded', initShell);
