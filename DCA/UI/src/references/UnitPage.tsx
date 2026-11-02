import { EMPTY_UID } from '../api/client';
import { arrangeTree, selfAndDescendants, unitApi, type Unit } from '../api/unit';
import { unitKindLabel, unitTypeApi, type UnitType } from '../api/unitType';
import { KindBadge } from '../ui/KindBadge';
import { IconFactory } from '../ui/icons';
import { Field } from '../ui/Modal';
import { inputClass, ReferencePage } from '../ui/ReferencePage';

const loadTypes = async () => (await unitTypeApi.list()).sort((a, b) => a.Name.localeCompare(b.Name));

export function UnitPage() {
  return (
    <ReferencePage<Unit, UnitType[]>
      api={unitApi}
      title="Подразделения"
      subtitle="Структура цеха: участки и склады. Вид подразделения берётся из его типа."
      icon={<IconFactory size={22} />}
      noun="подразделение"
      gender="n"
      newTitle="Новое подразделение"
      emptyHint="Начните с корня — «Цех», затем добавьте в него печь, стан и склады."
      emptyItem={() => ({ UId: EMPTY_UID, MnemoCode: '', Name: '', UnitTypeUId: null, ParentUId: null })}
      arrange={arrangeTree}
      searchBy={(x) => [x.MnemoCode, x.Name]}
      nameOf={(x) => x.Name}
      captionOf={(x) => x.MnemoCode}
      loadExtra={loadTypes}
      addBlockedReason={(types) =>
        types.length === 0 ? 'Сначала заведите типы подразделений — подразделение без типа не сохранить.' : null
      }
      columns={[
        {
          header: 'Наименование',
          render: (x) => (
            <span className="tree-cell" style={{ paddingLeft: (x.Depth ?? 0) * 22 }}>
              {(x.Depth ?? 0) > 0 && <span className="tree-branch">└</span>}
              {x.Name}
            </span>
          ),
        },
        { header: 'Мнемокод', render: (x) => <span className="tag">{x.MnemoCode}</span> },
        {
          header: 'Вид',
          render: (x) => <KindBadge kind={x.UnitKind} />,
        },
      ]}
      renderForm={({ form, setField, errors, isNew, items, extra: types }) => {
        const excluded = isNew ? new Set<string>() : selfAndDescendants(items, form.UId);
        return (
          <>
            <Field label="Мнемокод" required error={errors.MnemoCode} hint="Например, FURNACE">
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
                placeholder="Печь"
                value={form.Name}
                onChange={(e) => setField('Name', e.target.value)}
              />
            </Field>
            <Field label="Тип" required error={errors.UnitTypeUId}>
              <select
                className={inputClass(errors.UnitTypeUId, 'select')}
                value={form.UnitTypeUId ?? ''}
                onChange={(e) => setField('UnitTypeUId', e.target.value || null)}
              >
                <option value="">— выберите —</option>
                {types.map((t) => (
                  <option key={t.UId} value={t.UId}>
                    {t.Name}
                    {unitKindLabel(t.UnitKind) ? ` · ${unitKindLabel(t.UnitKind)}` : ''}
                  </option>
                ))}
              </select>
            </Field>
            <Field label="Входит в" error={errors.ParentUId} hint="Пусто — корень структуры">
              <select
                className={inputClass(errors.ParentUId, 'select')}
                value={form.ParentUId ?? ''}
                onChange={(e) => setField('ParentUId', e.target.value || null)}
              >
                <option value="">— корень —</option>
                {items
                  .filter((u) => !excluded.has(u.UId))
                  .map((u) => (
                    <option key={u.UId} value={u.UId}>
                      {'  '.repeat(u.Depth ?? 0)}
                      {u.Name}
                    </option>
                  ))}
              </select>
            </Field>
          </>
        );
      }}
    />
  );
}
