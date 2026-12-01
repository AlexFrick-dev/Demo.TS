import { referenceApi } from './client';

/** Уровень мнемокода (MnemoLevelDTO): путь узла дерева и его русское название. */
export interface MnemoLevel {
  UId: string;
  /** Путь от корня: WBF.ZONE01. */
  MnemoCode: string;
  /** Название последнего сегмента пути: «Зона 1». Пока не названо — сам сегмент. */
  Name: string;
}

export const mnemoLevelApi = referenceApi<MnemoLevel>('MnemoLevel');
