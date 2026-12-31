import { LayoutObjectType } from '../../api/client';

export interface PaletteItemDef {
  type: LayoutObjectType;
  labelTr: string;
  labelEn: string;
  prefix: string;
  defaultWidth: number;
  defaultHeight: number;
  color: string;
}

export const LAYOUT_PALETTE: PaletteItemDef[] = [
  { type: 'FactoryArea', labelTr: 'Fabrika Alanı', labelEn: 'Factory Area', prefix: 'ALN', defaultWidth: 260, defaultHeight: 180, color: '#334155' },
  { type: 'ProductionLine', labelTr: 'Üretim Hattı', labelEn: 'Production Line', prefix: 'HAT', defaultWidth: 220, defaultHeight: 90, color: '#1e3a5f' },
  { type: 'Workstation', labelTr: 'İş İstasyonu', labelEn: 'Workstation', prefix: 'IST', defaultWidth: 100, defaultHeight: 75, color: '#0284c7' },
  { type: 'Machine', labelTr: 'Makine', labelEn: 'Machine', prefix: 'MAK', defaultWidth: 95, defaultHeight: 75, color: '#06b6d4' },
  { type: 'Conveyor', labelTr: 'Konveyör', labelEn: 'Conveyor', prefix: 'KNV', defaultWidth: 140, defaultHeight: 36, color: '#64748b' },
  { type: 'Robot', labelTr: 'Robot', labelEn: 'Robot', prefix: 'RBT', defaultWidth: 80, defaultHeight: 80, color: '#8b5cf6' },
  { type: 'Warehouse', labelTr: 'Depo', labelEn: 'Warehouse', prefix: 'DEP', defaultWidth: 120, defaultHeight: 90, color: '#d97706' },
  { type: 'BufferZone', labelTr: 'Tampon Stok', labelEn: 'Buffer Zone', prefix: 'TMP', defaultWidth: 85, defaultHeight: 65, color: '#eab308' },
  { type: 'QualityControl', labelTr: 'Kalite Kontrol', labelEn: 'Quality Control', prefix: 'KK', defaultWidth: 95, defaultHeight: 75, color: '#10b981' },
  { type: 'MaintenanceArea', labelTr: 'Bakım Alanı', labelEn: 'Maintenance Area', prefix: 'BKM', defaultWidth: 100, defaultHeight: 75, color: '#f97316' },
  { type: 'ShippingArea', labelTr: 'Sevkiyat Alanı', labelEn: 'Shipping Area', prefix: 'SVK', defaultWidth: 120, defaultHeight: 90, color: '#14b8a6' },
];

export function getPaletteDef(type: LayoutObjectType): PaletteItemDef {
  return LAYOUT_PALETTE.find((p) => p.type === type) ?? LAYOUT_PALETTE[3];
}
