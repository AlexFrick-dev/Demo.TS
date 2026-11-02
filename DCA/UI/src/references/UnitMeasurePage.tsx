import { EMPTY_UID } from '../api/client';
import { unitMeasureApi, type UnitMeasure } from '../api/unitMeasure';
import { IconRuler } from '../ui/icons';
import { Field } from '../ui/Modal';
import { inputClass, ReferencePage } from '../ui/ReferencePage';

export function UnitMeasurePage() {
  return (
    <ReferencePage<UnitMeasure>
      api={unitMeasureApi}
      title="Единицы измерения"
      subtitle="В чём измеряются технологические параметры: температура, время, усилие, скорость."
      icon={<IconRuler size={22} />}
      noun="единицу"
      gender="f"
      newTitle="Новая единица"
      emptyHint="Добавьте первую — например, градус Цельсия."
      emptyItem={() => ({ UId: EMPTY_UID, Code: null, MnemoCode: '', Name: '', ShortName: '', Precision: 0 })}
      sort={byCode}
      searchBy={(x) => [x.Code, x.MnemoCode, x.Name, x.ShortName]}
      nameOf={(x) => x.Name}
      captionOf={(x) => x.MnemoCode}
      columns={[
        { header: 'Код', numeric: true, className: 'code', render: (x) => x.Code },
        { header: 'Мнемокод', render: (x) => <span className="tag">{x.MnemoCode}</span> },
        { header: 'Наименование', render: (x) => x.Name },
        { header: 'Обозначение', className: 'symbol', render: (x) => x.ShortName },
        { header: 'Точность', numeric: true, render: (x) => precisionSample(x.Precision) },
      ]}
      renderForm={({ form, setField, errors }) => (
        <>
          <div className="field-row">
            <Field label="Код" required error={errors.Code} hint="Числовой, уникальный">
              <input
                className={inputClass(errors.Code, 'mono')}
                type="number"
                min={0}
                autoFocus
                value={form.Code ?? ''}
                onChange={(e) => setField('Code', e.target.value === '' ? null : Number(e.target.value))}
              />
            </Field>
            <Field label="Мнемокод" required error={errors.MnemoCode} hint="Например, CEL">
              <input
                className={inputClass(errors.MnemoCode, 'mono')}
                value={form.MnemoCode}
                onChange={(e) => setField('MnemoCode', e.target.value.toUpperCase())}
              />
            </Field>
          </div>
          <Field label="Наименование" required error={errors.Name}>
            <input
              className={inputClass(errors.Name)}
              placeholder="градус Цельсия"
              value={form.Name}
              onChange={(e) => setField('Name', e.target.value)}
            />
          </Field>
          <div className="field-row">
            <Field label="Обозначение" error={errors.ShortName}>
              <input
                className={inputClass(errors.ShortName)}
                placeholder="°C"
                value={form.ShortName ?? ''}
                onChange={(e) => setField('ShortName', e.target.value)}
              />
            </Field>
            <Field label="Точность" error={errors.Precision} hint={`Отображение: ${precisionSample(form.Precision)}`}>
              <input
                className={inputClass(errors.Precision)}
                type="number"
                min={0}
                max={6}
                value={form.Precision}
                onChange={(e) => setField('Precision', Number(e.target.value))}
              />
            </Field>
          </div>
        </>
      )}
    />
  );
}

const byCode = (a: UnitMeasure, b: UnitMeasure) => (a.Code ?? 0) - (b.Code ?? 0);

/** Пример числа с заданной точностью: 0 → «123», 2 → «123,46». */
function precisionSample(precision: number) {
  const p = Math.max(0, Math.min(6, precision || 0));
  return (123.456789).toLocaleString('ru-RU', { minimumFractionDigits: p, maximumFractionDigits: p });
}
