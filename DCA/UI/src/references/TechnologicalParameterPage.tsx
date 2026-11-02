import { EMPTY_UID } from '../api/client';
import { technologicalParameterApi, type TechnologicalParameter } from '../api/technologicalParameter';
import { unitMeasureApi, type UnitMeasure } from '../api/unitMeasure';
import { IconGauge } from '../ui/icons';
import { Field } from '../ui/Modal';
import { inputClass, ReferencePage } from '../ui/ReferencePage';

export function TechnologicalParameterPage() {
  return (
    <ReferencePage<TechnologicalParameter, UnitMeasure[]>
      api={technologicalParameterApi}
      title="Технологические параметры"
      subtitle="Что измеряем по операции. Один агрегат — один параметр: «Температура макс.», «Температура сред.»."
      icon={<IconGauge size={22} />}
      noun="параметр"
      gender="m"
      newTitle="Новый параметр"
      emptyHint="Добавьте первый — например, «Температура макс.» в °C."
      emptyItem={() => ({ UId: EMPTY_UID, MnemoCode: '', Name: '', UnitMeasureUId: null })}
      sort={byMnemoCode}
      searchBy={(x) => [x.MnemoCode, x.Name, x.UnitMeasureShortName]}
      nameOf={(x) => x.Name}
      captionOf={(x) => x.MnemoCode}
      loadExtra={loadUnits}
      addBlockedReason={(units) =>
        units.length === 0 ? 'Сначала заведите единицы измерения — параметр без единицы не сохранить.' : null
      }
      columns={[
        { header: 'Мнемокод', render: (x) => <span className="tag">{x.MnemoCode}</span> },
        { header: 'Наименование', render: (x) => x.Name },
        {
          header: 'Ед. изм.',
          className: 'symbol',
          render: (x) => x.UnitMeasureShortName ?? <span className="muted">—</span>,
        },
      ]}
      renderForm={({ form, setField, errors, extra: units }) => (
        <>
          <Field label="Мнемокод" required error={errors.MnemoCode} hint="Например, TEMP_MAX">
            <input
              className={inputClass(errors.MnemoCode, 'mono')}
              autoFocus
              value={form.MnemoCode}
              onChange={(e) => setField('MnemoCode', e.target.value.toUpperCase())}
            />
          </Field>
          <Field label="Наименование" required error={errors.Name}>
            <input
              className={inputClass(errors.Name)}
              placeholder="Температура макс."
              value={form.Name}
              onChange={(e) => setField('Name', e.target.value)}
            />
          </Field>
          <Field label="Единица измерения" required error={errors.UnitMeasureUId}>
            <select
              className={inputClass(errors.UnitMeasureUId, 'select')}
              value={form.UnitMeasureUId ?? ''}
              onChange={(e) => setField('UnitMeasureUId', e.target.value || null)}
            >
              <option value="">— выберите —</option>
              {units.map((u) => (
                <option key={u.UId} value={u.UId}>
                  {u.Name}
                  {u.ShortName ? ` (${u.ShortName})` : ''}
                </option>
              ))}
            </select>
          </Field>
        </>
      )}
    />
  );
}

const byMnemoCode = (a: TechnologicalParameter, b: TechnologicalParameter) => a.MnemoCode.localeCompare(b.MnemoCode);

const loadUnits = async () => (await unitMeasureApi.list()).sort((a, b) => a.Name.localeCompare(b.Name));
