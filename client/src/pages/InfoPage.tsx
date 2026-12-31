import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  CheckCircle2,
  AlertTriangle,
  ArrowRight,
  BookOpen,
  Factory,
  PenTool,
  Cpu,
  Users,
  Boxes,
  Package,
  ClipboardList,
  PlayCircle,
  BarChart3,
  FlaskConical,
  Thermometer,
  Zap,
  ShieldCheck,
} from 'lucide-react';
import { api, FactoryReadinessDto } from '../api/client';
import { useFactoryStore } from '../store/useFactoryStore';

const SETUP_STEPS = [
  {
    step: 1,
    title: 'Fabrika ve Versiyon Oluşturun',
    route: '/factories',
    icon: Factory,
    summary:
      'İlk olarak sanal fabrikanızı tanımlayın (kod, boyutlar, sektör). Her değişikliğin simülasyon sonuçlarını etkilememesi için konfigürasyon versiyonları (v1.0, v1.1) oluşturun.',
    tips: [
      'Taslak versiyon üzerinde düzenleme yapın, simülasyon öncesi versiyonu kilitleyin.',
      'Üst çubuktaki fabrika seçici ile organizasyonunuzdaki fabrikalar arasında anında geçiş yapabilirsiniz.',
    ],
  },
  {
    step: 2,
    title: '2D Fabrika Yerleşimini Tasarlayın',
    route: '/designer',
    icon: PenTool,
    summary:
      'Sol paletten Depo, Tampon Stok, Makine, Robot, Konveyör, Kalite Kontrol ve Sevkiyat Alanı gibi 11 nesneyi sürükleyip bırakın.',
    tips: [
      '"Bağlantı Çiz" modu ile istasyonlar arası akış oklarını çizin, taşıma süresi (sn) ve kapasite tanımlayın.',
      'Nesne kodlarını (örn. CNC-01, RBT-01) Makine Kütüphanesindeki kodlarla aynı tutarsanız canlı simülasyonda durum renkleri otomatik eşleşir.',
    ],
  },
  {
    step: 3,
    title: 'Makineleri ve İş Merkezlerini Tanımlayın',
    route: '/machines',
    icon: Cpu,
    summary:
      'Hazır endüstriyel makine şablonlarından (5-Eksen CNC, Hidrolik Pres, Kaynak Robotu vb.) ekleyin veya özel makine oluşturun. İş Merkezleri ekranında makineleri hatlara gruplayın.',
    tips: [
      'Çevrim süresi, Setup süresi, MTBF (ortalama arızalar arası süre), MTTR (tamir süresi), Fire (%) ve Enerji (kW) değerlerini girin.',
      'İş Merkezlerinde giriş/çıkış tampon kapasitelerini belirleyerek darboğaz ve blokaj davranışlarını modelleyin.',
    ],
  },
  {
    step: 4,
    title: 'Çalışan Yetkinliklerini ve Vardiyaları Ayarlayın',
    route: '/employees',
    icon: Users,
    summary:
      'Operatör kartlarını, 1-5 arası yetkinlik seviyelerini, saatlik/mesai maliyetlerini ve vardiya takvimlerini (molalar, yemek araları, devir-teslim) tanımlayın.',
    tips: [
      'Bir makine Min. Yetkinlik = 4 istiyorsa, simülasyon yalnızca seviyesi >= 4 olan müsait operatörleri o makineye atar.',
      'Operatör yetersizliğinde makine otomatik olarak "Operatör Bekliyor" durumuna geçer.',
    ],
  },
  {
    step: 5,
    title: 'Depo ve Başlangıç Stoklarını Girin',
    route: '/inventory',
    icon: Boxes,
    summary:
      'Hammadde, Yarı Mamul, Mamul, Yardımcı Malzeme, Sarf ve Yedek Parça kartlarını oluşturun. Depolara lot bazlı başlangıç stok girişi yapın.',
    tips: [
      'Minimum stok ve emniyet stoğu eşiklerini tanımlayarak kritik uyarıları takip edin.',
      'Simülasyonda hammadde biterse istasyon "Malzeme Bekliyor" durumuna düşer.',
    ],
  },
  {
    step: 6,
    title: 'Ürün Reçetesi (BOM) ve Operasyon Rotası Oluşturun',
    route: '/products',
    icon: Package,
    summary:
      'Üretilecek her ürün için hangi malzemeden kaç adet tüketileceğini (BOM) ve ürünün hangi iş merkezlerinden sırayla geçeceğini (Rota) tanımlayın.',
    tips: [
      'Her rota adımında Setup süresi, Çevrim süresi, Operatör ihtiyacı ve bir sonraki istasyona taşıma süresi belirlenir.',
    ],
  },
  {
    step: 7,
    title: 'İş Emirlerini Açın ve Öncelik Kuralı Seçin',
    route: '/work-orders',
    icon: ClipboardList,
    summary:
      'Üretilecek ürün, miktar ve termin tarihini girerek iş emri oluşturun. Çizelgeleme kuralını (FIFO, LIFO, EDD, SPT, Manuel) belirleyin.',
    tips: [
      'İş emri seçildiğinde sistem BOM üzerinden toplam malzeme ihtiyacını ve tahmini üretim süresini otomatik hesaplar.',
    ],
  },
  {
    step: 8,
    title: 'Canlı Simülasyonu Çalıştırın, Analiz Edin ve Optimize Edin',
    route: '/simulation',
    icon: PlayCircle,
    summary:
      'Simülasyon ekranında tohum (seed), süre ve arıza modelini (MTBF/Weibull) seçip Başlat’a basın. 2D/3D görünümde canlı durumu izleyin, KPI’ları inceleyin ve Senaryo Laboratuvarında kıyaslayın.',
    tips: [
      'Simülasyon çalışırken sağ panelden Makine Arızası, Enerji Kesintisi, Malzeme Durdurma veya Ortam Sıcaklığı Artışı gibi olayları manuel tetikleyebilirsiniz.',
      'Analiz & Raporlar ekranından OEE ve Darboğaz makineyi görün; Senaryo Laboratuvarında ek makine/operatör senaryolarını çoklu tohumla test edin.',
    ],
  },
];

const MACHINE_STATE_LEGEND = [
  { name: 'Çalışıyor (Running)', color: 'bg-emerald-500', desc: 'Makine aktif olarak parça işliyor.' },
  { name: 'Bekliyor (Idle)', color: 'bg-slate-600', desc: 'Boşta, yeni iş emri bekliyor.' },
  { name: 'Setup', color: 'bg-blue-500', desc: 'Ürün değişimi / kalıp hazırlığı yapılıyor.' },
  { name: 'Arızalı (Failed)', color: 'bg-red-500', desc: 'Plansız arıza nedeniyle durdu, tamir bekliyor.' },
  { name: 'Bakımda (Maintenance)', color: 'bg-orange-500', desc: 'Planlı bakım veya onarım sürüyor.' },
  { name: 'Malzeme Bekliyor', color: 'bg-amber-500', desc: 'BOM hammaddesi yetersiz veya tedarik durdu.' },
  { name: 'Operatör Bekliyor', color: 'bg-yellow-500', desc: 'Gerekli yetkinlikte boş operatör yok.' },
  { name: 'Bloke (Blocked)', color: 'bg-purple-500', desc: 'Çıkış tamponu dolu, sonraki istasyon müsait değil.' },
  { name: 'Kapalı (Off)', color: 'bg-slate-800', desc: 'Vardiya dışı veya enerji kesintisi.' },
];

export function InfoPage() {
  const { selectedFactoryId } = useFactoryStore();
  const [readiness, setReadiness] = useState<FactoryReadinessDto | null>(null);

  useEffect(() => {
    if (!selectedFactoryId) {
      setReadiness(null);
      return;
    }
    api.factories.readiness(selectedFactoryId).then(setReadiness).catch(() => {});
  }, [selectedFactoryId]);

  return (
    <div className="space-y-8 max-w-6xl">
      {/* Header */}
      <div className="rounded-xl border border-cyan-500/30 bg-gradient-to-r from-slate-900 via-slate-900 to-cyan-950/40 p-6">
        <div className="flex items-start gap-4">
          <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-xl bg-cyan-500/15 text-cyan-400 ring-1 ring-cyan-500/30">
            <BookOpen className="h-6 w-6" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-slate-100">
              Digital Factory Simulator (DFS) — Kullanım Kılavuzu ve Çalışma Rehberi
            </h1>
            <p className="mt-1.5 text-sm text-slate-300">
              Sıfırdan sanal bir fabrika kurmak, gerçek üretim kısıtlarıyla ayrık olay simülasyonu çalıştırmak ve darboğazları optimize etmek için aşağıdaki 8 adımı takip edin.
            </p>
          </div>
        </div>
      </div>

      {/* Live Factory Readiness Checklist */}
      {readiness && (
        <div className="rounded-xl border border-slate-800 bg-slate-900/90 p-6 space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <div>
              <h2 className="text-base font-bold text-slate-100">
                Canlı Simülasyon Hazırlık Kontrolü — {readiness.factoryCode} ({readiness.factoryName})
              </h2>
              <p className="text-xs text-slate-400">
                Seçili fabrikanızdaki verilerin eksiksiz simülasyon için hazır olup olmadığını anlık kontrol eder.
              </p>
            </div>
            <div className="flex items-center gap-3">
              <span
                className={`rounded-full px-3 py-1 text-xs font-semibold ${
                  readiness.isSimulationReady
                    ? 'bg-emerald-500/15 text-emerald-300 ring-1 ring-emerald-500/30'
                    : 'bg-amber-500/15 text-amber-300 ring-1 ring-amber-500/30'
                }`}
              >
                {readiness.completedSteps} / {readiness.totalSteps} Adım Hazır
              </span>
              {readiness.isSimulationReady && (
                <Link
                  to="/simulation"
                  className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500"
                >
                  <PlayCircle className="h-4 w-4" /> Simülasyona Geç
                </Link>
              )}
            </div>
          </div>

          <div className="grid grid-cols-1 gap-2.5 md:grid-cols-2 lg:grid-cols-4">
            {readiness.steps.map((s) => (
              <Link
                key={s.key}
                to={s.route}
                className={`flex items-start gap-2.5 rounded-lg border p-3 text-xs transition ${
                  s.isReady
                    ? 'border-emerald-500/30 bg-emerald-500/5 hover:border-emerald-500/50'
                    : 'border-amber-500/30 bg-amber-500/5 hover:border-amber-500/50'
                }`}
              >
                {s.isReady ? (
                  <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-400" />
                ) : (
                  <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0 text-amber-400" />
                )}
                <div className="min-w-0 flex-1">
                  <div className="font-semibold text-slate-100">{s.title}</div>
                  <div className="mt-0.5 text-[11px] text-slate-400">{s.description}</div>
                  <div className="mt-1 font-mono text-[10px] text-cyan-300">Kayıt: {s.count}</div>
                </div>
              </Link>
            ))}
          </div>
        </div>
      )}

      {/* 8-Step Walkthrough */}
      <div className="space-y-4">
        <h2 className="text-lg font-bold text-slate-100">Adım Adım Fabrika Kurgulama ve Simülasyon Akışı</h2>
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          {SETUP_STEPS.map((s) => {
            const Icon = s.icon;
            return (
              <div
                key={s.step}
                className="flex flex-col justify-between rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-3"
              >
                <div className="space-y-2.5">
                  <div className="flex items-center justify-between">
                    <div className="flex items-center gap-2.5">
                      <span className="flex h-7 w-7 items-center justify-center rounded-full bg-cyan-500/20 font-mono text-xs font-bold text-cyan-300">
                        {s.step}
                      </span>
                      <h3 className="font-semibold text-slate-100">{s.title}</h3>
                    </div>
                    <Icon className="h-5 w-5 text-cyan-400" />
                  </div>
                  <p className="text-xs leading-relaxed text-slate-300">{s.summary}</p>
                  <ul className="space-y-1 text-[11px] text-slate-400">
                    {s.tips.map((tip, idx) => (
                      <li key={idx} className="flex items-start gap-1.5">
                        <span className="text-cyan-400">•</span>
                        <span>{tip}</span>
                      </li>
                    ))}
                  </ul>
                </div>
                <div className="pt-2">
                  <Link
                    to={s.route}
                    className="inline-flex items-center gap-1.5 text-xs font-medium text-cyan-400 hover:text-cyan-300"
                  >
                    <span>İlgili Ekrana Git</span>
                    <ArrowRight className="h-3.5 w-3.5" />
                  </Link>
                </div>
              </div>
            );
          })}
        </div>
      </div>

      {/* Real Shop-Floor Environment & Machine States */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4">
          <h2 className="text-sm font-bold uppercase tracking-wider text-slate-200">
            Fabrika Çalışma Ortamı & Fiziksel Etkenler
          </h2>
          <div className="space-y-3 text-xs text-slate-300">
            <div className="flex items-start gap-3 rounded-lg border border-slate-800 bg-slate-950/60 p-3">
              <Thermometer className="mt-0.5 h-4 w-4 shrink-0 text-rose-400" />
              <div>
                <div className="font-semibold text-slate-100">Ortam Sıcaklığı ve Kalite İlişkisi</div>
                <p className="mt-0.5 text-slate-400">
                  İdeal atölye sıcaklığı 18–28°C aralığıdır. Simülasyon sırasında sıcaklığı 38°C’ye çıkardığınızda termal genleşme ve soğutma kayıpları nedeniyle fire oranı otomatik olarak artar.
                </p>
              </div>
            </div>
            <div className="flex items-start gap-3 rounded-lg border border-slate-800 bg-slate-950/60 p-3">
              <Zap className="mt-0.5 h-4 w-4 shrink-0 text-yellow-400" />
              <div>
                <div className="font-semibold text-slate-100">Enerji Kesintisi & Enerji Maliyeti</div>
                <p className="mt-0.5 text-slate-400">
                  Her makinenin kW tüketimi çalışma ve setup süresiyle çarpılarak toplam kWh hesaplanır. Enerji kesintisi tetiklendiğinde tüm makineler Off durumuna geçer ve iş emirleri duraklar.
                </p>
              </div>
            </div>
            <div className="flex items-start gap-3 rounded-lg border border-slate-800 bg-slate-950/60 p-3">
              <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0 text-emerald-400" />
              <div>
                <div className="font-semibold text-slate-100">Deterministik Tekrarlanabilirlik</div>
                <p className="mt-0.5 text-slate-400">
                  Aynı fabrika versiyonu ve aynı rastgele tohum (örn. Seed = 42) ile çalıştırılan simülasyonlar her zaman birebir aynı sonucu verir; böylece mühendislik iyileştirmeleri güvenle kıyaslanır.
                </p>
              </div>
            </div>
          </div>
        </div>

        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4">
          <h2 className="text-sm font-bold uppercase tracking-wider text-slate-200">
            Canlı Simülasyon Makine Durum Renkleri
          </h2>
          <div className="grid grid-cols-1 gap-2 sm:grid-cols-2 text-xs">
            {MACHINE_STATE_LEGEND.map((st) => (
              <div
                key={st.name}
                className="flex items-start gap-2.5 rounded-lg border border-slate-800 bg-slate-950/60 p-2.5"
              >
                <span className={`mt-1 h-3 w-3 shrink-0 rounded-sm ${st.color}`} />
                <div>
                  <div className="font-semibold text-slate-100">{st.name}</div>
                  <div className="text-[11px] text-slate-400">{st.desc}</div>
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* KPI & Scenario Playbook */}
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 text-xs">
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-2">
          <div className="flex items-center gap-2 font-bold text-slate-100 text-sm">
            <BarChart3 className="h-4 w-4 text-cyan-400" />
            OEE ve Darboğaz Nasıl Yorumlanır?
          </div>
          <p className="text-slate-300 leading-relaxed">
            <strong>OEE = Availability × Performance × Quality</strong>. Raporlar ekranında kullanım oranı (% Utilization) en yüksek olan makine otomatik olarak <strong>DARBOĞAZ</strong> olarak işaretlenir. Fabrikadaki toplam çıktı hızını artırmak için öncelikle darboğaz makinenin çevrim süresini, setup süresini veya arıza sıklığını iyileştirin.
          </p>
        </div>
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-2">
          <div className="flex items-center gap-2 font-bold text-slate-100 text-sm">
            <FlaskConical className="h-4 w-4 text-emerald-400" />
            Senaryo Laboratuvarı İpucu
          </div>
          <p className="text-slate-300 leading-relaxed">
            Ana fabrika ayarlarınızı bozmadan <strong>Senaryo Laboratuvarı</strong>’nda "+1 Ek Makine" veya "Çevrim ×0.85" gibi alternatifler oluşturun ve 5 farklı tohumla (Monte Carlo) çalıştırarak OEE, Throughput ve Birim Maliyet kazancını istatistiksel olarak kıyaslayın.
          </p>
        </div>
      </div>
    </div>
  );
}
