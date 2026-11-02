import { EMPTY_UID } from '../api/client';
import { unitKindLabel, unitKindLabels, unitTypeApi, type UnitKind, type UnitType } from '../api/unitType';
import { KindBadge } from '../ui/KindBadge';
import { IconLayers } from '../ui/icons';
import { Field } from '../ui/Modal';
import { inputClass, ReferencePage } from '../ui/ReferencePage';

export function UnitTypePage() {
  return (
    <ReferencePage<UnitType>
      api={unitTypeApi}
      title="Типы подразделений"
      subtitle="Классы подразделений: цех, участок, склад. Вид задаёт, как платформа обращается с подразделением."
      icon={<IconLayers size={22} />}
      noun="тип"
      gender="m"
      newTitle="Новый тип"
      emptyHint="Добавьте первый — например, «Участок» с видом «Производство»."
      emptyItem={() => ({ UId: EMPTY_UID, MnemoCode: '', Name: '', UnitKind: 'None' })}
      sort={(a, b) => a.MnemoCode.localeCompare(b.MnemoCode)}
      searchBy={(x) => [x.MnemoCode, x.Name, unitKindLabel(x.UnitKind)]}
      nameOf={(x) => x.Name}
      captionOf={(x) => x.MnemoCode}
      columns={[
        { header: 'Мнемокод', render: (x) => <span className="tag">{x.MnemoCode}</span> },
        { header: 'Наименование', render: (x) => x.Name },
        { header: 'Вид', render: (x) => <KindBadge kind={x.UnitKind} /> },
      ]}
      renderForm={({ form, setField, errors }) => (
        <>
          <Field label="Мнемокод" required error={errors.MnemoCode} hint="Например, AREA">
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
              placeholder="Участок"
              value={form.Name}
              onChange={(e) => setField('Name', e.target.value)}
            />
          </Field>
          <Field label="Вид подразделения" required error={errors.UnitKind}>
            <select
              className={inputClass(errors.UnitKind, 'select')}
              value={form.UnitKind}
              onChange={(e) => setField('UnitKind', e.target.value as UnitKind)}
            >
              <option value="None">— выберите —</option>
              {Object.entries(unitKindLabels).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </select>
          </Field>
        </>
      )}
    />
  );
}
