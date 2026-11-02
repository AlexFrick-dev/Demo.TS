import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { EMPTY_UID, errorText, type SavingResult } from '../api/client';
import { technologicalOperationApi, type TechnologicalOperation } from '../api/technologicalOperation';
import { technologicalParameterApi, type TechnologicalParameter } from '../api/technologicalParameter';
import {
  calcMethodApi,
  calculationMethodLabels,
  operationParameterApi,
  OperationUnitType,
  operationUnitApi,
  operationUnitTypeLabels,
  type CalcMethod,
  type CalculationMethod,
  type OperationParameter,
  type OperationUnit,
} from '../api/technology';
import { arrangeTree, unitApi, type Unit } from '../api/unit';
import { Skeleton } from '../ui/common';
import { useConfirm } from '../ui/confirm';
import { IconCog, IconFactory, IconPlus, IconSigma, IconTrash } from '../ui/icons';
import { PageHeader } from '../ui/Layout';
import { Field, Modal } from '../ui/Modal';
import { inputClass } from '../ui/ReferencePage';
import { useToast } from '../ui/toast';

interface Data {
  pairs: OperationUnit[];
  methods: CalcMethod[];
  units: Unit[];
  operations: TechnologicalOperation[];
  parameters: TechnologicalParameter[];
  links: OperationParameter[];
}

const methodOptions = Object.entries(calculationMethodLabels) as [CalculationMethod, string][];

/** Ошибки сохранения одной строкой — для тоста. */
const savingErrors = (r: SavingResult) => Object.values(r.ValidationErrors ?? {}).join('; ') || r.Message || 'Не сохранено';

/** Технология: какие операции на каком подразделении и как считать параметры операции — методы расчёта. */
export function TechnologyPage() {
  const toast = useToast();
  const confirm = useConfirm();
  const [data, setData] = useState<Data | null>(null);
  const [params, setParams] = useSearchParams();
  const [pairForm, setPairForm] = useState<OperationUnit | null>(null);
  const [pairErrors, setPairErrors] = useState<Record<string, string>>({});
  const [newRow, setNewRow] = useState<{ parameter: string; method: CalculationMethod }>({ parameter: '', method: 'Max' });

  const load = useCallback(async () => {
    try {
      const [pairs, methods, units, operations, parameters, links] = await Promise.all([
        operationUnitApi.list(),
        calcMethodApi.list(),
        unitApi.list(),
        technologicalOperationApi.list(),
        technologicalParameterApi.list(),
        operationParameterApi.list(),
      ]);
      setData({ pairs, methods, units: arrangeTree(units), operations, parameters, links });
    } catch (e) {
      toast.error(errorText(e));
    }
  }, [toast]);

  useEffect(() => {
    void load();
  }, [load]);

  const byId = useMemo(() => {
    const map = <T extends { UId: string }>(list: T[] = []) => new Map(list.map((x) => [x.UId, x]));
    return { unit: map(data?.units), operation: map(data?.operations), parameter: map(data?.parameters) };
  }, [data]);

  const opName = (p: OperationUnit) => byId.operation.get(p.TechnologicalOperationUId ?? '')?.Name ?? '?';

  const selected = data?.pairs.find((p) => p.UId === params.get('pair')) ?? null;
  const select = (uid: string | null) => setParams(uid ? { pair: uid } : {}, { replace: true });

  // Подразделения дерева, у которых есть пары, — в порядке дерева.
  const groups = useMemo(
    () =>
      (data?.units ?? [])
        .map((unit) => ({
          unit,
          pairs: data!.pairs
            .filter((p) => p.UnitUId === unit.UId)
            .sort((a, b) => opName(a).localeCompare(opName(b))),
        }))
        .filter((g) => g.pairs.length > 0),
    [data, byId],
  );

  const pairMethods = useMemo(
    () =>
      selected
        ? data!.methods
            .filter((m) => m.UnitUId === selected.UnitUId && m.TechnologicalOperationUId === selected.TechnologicalOperationUId)
            .sort((a, b) =>
              (byId.parameter.get(a.TechnologicalParameterUId ?? '')?.MnemoCode ?? '').localeCompare(
                byId.parameter.get(b.TechnologicalParameterUId ?? '')?.MnemoCode ?? '',
              ),
            )
        : [],
    [selected, data, byId],
  );

  // Метод можно задать только параметру операции — связи «операция + параметр».
  const operationParameters = selected
    ? (data?.links ?? [])
        .filter((l) => l.TechnologicalOperationUId === selected.TechnologicalOperationUId)
        .map((l) => byId.parameter.get(l.TechnologicalParameterUId ?? ''))
        .filter((p): p is TechnologicalParameter => p !== undefined)
    : [];

  const freeParameters = operationParameters
    .filter((p) => !pairMethods.some((m) => m.TechnologicalParameterUId === p.UId))
    .sort((a, b) => a.MnemoCode.localeCompare(b.MnemoCode));

  // ---------- Пары ----------

  async function savePair() {
    if (!pairForm) return;
    try {
      const result = await operationUnitApi.save(pairForm);
      if (!result.IsSuccess) {
        setPairErrors(result.ValidationErrors ?? {});
        if (result.Message) toast.error(result.Message);
        return;
      }
      toast.success('Операция назначена');
      setPairForm(null);
      await load();
      select(result.UId);
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function changePairType(pair: OperationUnit, type: OperationUnitType) {
    try {
      const result = await operationUnitApi.save({ ...pair, Type: type });
      if (!result.IsSuccess) toast.error(savingErrors(result));
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function removePair(pair: OperationUnit) {
    const unit = byId.unit.get(pair.UnitUId ?? '')?.Name;
    const ok = await confirm({
      title: 'Снять операцию с подразделения?',
      text: (
        <>
          «{opName(pair)}» на «{unit}» будет снята вместе с методами расчёта ({pairMethods.length}).
        </>
      ),
      confirmText: 'Снять',
      danger: true,
    });
    if (!ok) return;
    try {
      await operationUnitApi.removeWithCalcMethods(pair.UId);
      toast.success('Операция снята');
      select(null);
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  // ---------- Методы ----------

  async function addMethod() {
    if (!selected || !newRow.parameter) return;
    try {
      const result = await calcMethodApi.save({
        UId: EMPTY_UID,
        UnitUId: selected.UnitUId,
        TechnologicalOperationUId: selected.TechnologicalOperationUId,
        TechnologicalParameterUId: newRow.parameter,
        CalculationMethod: newRow.method,
      });
      if (!result.IsSuccess) {
        toast.error(savingErrors(result));
        return;
      }
      setNewRow({ parameter: '', method: 'Max' });
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function changeMethod(method: CalcMethod, value: CalculationMethod) {
    try {
      const result = await calcMethodApi.save({ ...method, CalculationMethod: value });
      if (!result.IsSuccess) toast.error(savingErrors(result));
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function removeMethod(method: CalcMethod) {
    try {
      const result = await calcMethodApi.remove(method.UId);
      if (!result.IsSuccess) toast.error(result.Message ?? 'Не удалось удалить');
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  // ---------- Разметка ----------

  const noRefs = data && (data.units.length === 0 || data.operations.length === 0);

  return (
    <>
      <PageHeader
        section="Справочники"
        title="Технология"
        subtitle="Какие операции выполняются на подразделении и как по каждой считать её параметры."
        actions={
          <button
            className="btn btn-primary"
            disabled={!data || !!noRefs}
            onClick={() => {
              setPairForm({ UId: EMPTY_UID, UnitUId: null, TechnologicalOperationUId: null, Type: OperationUnitType.Period });
              setPairErrors({});
            }}
          >
            <IconPlus /> Назначить операцию
          </button>
        }
      />

      {noRefs && <div className="notice">Сначала заведите подразделения и технологические операции.</div>}

      <div className="split">
        <div className="card pane-list">
          {!data ? (
            <Skeleton />
          ) : groups.length === 0 ? (
            <div className="empty">
              <div className="empty-icon">
                <IconFactory size={22} />
              </div>
              <div className="empty-title">Операции не назначены</div>
              <div>Назначьте подразделению операцию — например, «Печь → Нагрев».</div>
            </div>
          ) : (
            groups.map(({ unit, pairs }) => (
              <div key={unit.UId} className="pair-group">
                <div className="pair-group-title">
                  <IconFactory /> {unit.Name}
                </div>
                {pairs.map((p) => {
                  const count = data.methods.filter(
                    (m) => m.UnitUId === p.UnitUId && m.TechnologicalOperationUId === p.TechnologicalOperationUId,
                  ).length;
                  return (
                    <button
                      key={p.UId}
                      className={`pair-item${p.UId === selected?.UId ? ' active' : ''}`}
                      onClick={() => select(p.UId)}
                    >
                      <IconCog />
                      <span className="pair-name">{opName(p)}</span>
                      <span className="pair-count">{count}</span>
                    </button>
                  );
                })}
              </div>
            ))
          )}
        </div>

        <div className="card pane-detail">
          {!selected ? (
            <div className="empty">
              <div className="empty-icon">
                <IconSigma size={22} />
              </div>
              <div className="empty-title">Выберите операцию слева</div>
              <div>Здесь появятся её параметры и методы расчёта.</div>
            </div>
          ) : (
            <>
              <div className="detail-header">
                <div>
                  <div className="breadcrumb">{byId.unit.get(selected.UnitUId ?? '')?.Name}</div>
                  <h2>{opName(selected)}</h2>
                </div>
                <div className="detail-actions">
                  <select
                    className="input select compact"
                    value={selected.Type}
                    title="Тип операции на подразделении"
                    onChange={(e) => changePairType(selected, Number(e.target.value) as OperationUnitType)}
                  >
                    {Object.entries(operationUnitTypeLabels).map(([v, l]) => (
                      <option key={v} value={v}>
                        {l}
                      </option>
                    ))}
                  </select>
                  <button className="icon-btn danger" title="Снять операцию" onClick={() => removePair(selected)}>
                    <IconTrash />
                  </button>
                </div>
              </div>

              <table className="table">
                <thead>
                  <tr>
                    <th>Параметр</th>
                    <th>Ед. изм.</th>
                    <th>Метод расчёта</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {pairMethods.map((m) => {
                    const p = byId.parameter.get(m.TechnologicalParameterUId ?? '');
                    return (
                      <tr key={m.UId}>
                        <td>
                          <span className="tag">{p?.MnemoCode ?? '?'}</span> {p?.Name}
                        </td>
                        <td className="symbol">{p?.UnitMeasureShortName ?? <span className="muted">—</span>}</td>
                        <td>
                          <select
                            className={`input select compact method-${m.CalculationMethod}`}
                            value={m.CalculationMethod}
                            onChange={(e) => changeMethod(m, e.target.value as CalculationMethod)}
                          >
                            {methodOptions.map(([v, l]) => (
                              <option key={v} value={v}>
                                {l}
                              </option>
                            ))}
                          </select>
                        </td>
                        <td className="actions">
                          <button className="icon-btn danger" title="Убрать параметр" onClick={() => removeMethod(m)}>
                            <IconTrash />
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                  <tr className="add-row">
                    <td colSpan={2}>
                      <select
                        className="input select compact"
                        value={newRow.parameter}
                        disabled={freeParameters.length === 0}
                        onChange={(e) => setNewRow({ ...newRow, parameter: e.target.value })}
                      >
                        <option value="">
                          {operationParameters.length === 0
                            ? 'У операции нет параметров'
                            : freeParameters.length === 0
                              ? 'Все параметры добавлены'
                              : '+ Добавить параметр…'}
                        </option>
                        {freeParameters.map((p) => (
                          <option key={p.UId} value={p.UId}>
                            {p.MnemoCode} — {p.Name}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td>
                      <select
                        className="input select compact"
                        value={newRow.method}
                        onChange={(e) => setNewRow({ ...newRow, method: e.target.value as CalculationMethod })}
                      >
                        {methodOptions.map(([v, l]) => (
                          <option key={v} value={v}>
                            {l}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td className="add-cell">
                      <button className="btn btn-primary compact" disabled={!newRow.parameter} onClick={addMethod}>
                        <IconPlus />
                      </button>
                    </td>
                  </tr>
                </tbody>
              </table>
              <div className="detail-hint">
                Параметры операции назначаются на экране «Технологические операции». Строка с методом расчёта — измерение: DCA отправляет его в TS.
              </div>
            </>
          )}
        </div>
      </div>

      {pairForm && data && (
        <Modal
          title="Назначить операцию"
          subtitle="Подразделение и технологическая операция"
          submitText="Назначить"
          onClose={() => setPairForm(null)}
          onSubmit={savePair}
        >
          <Field label="Подразделение" required error={pairErrors.UnitUId}>
            <select
              className={inputClass(pairErrors.UnitUId, 'select')}
              autoFocus
              value={pairForm.UnitUId ?? ''}
              onChange={(e) => setPairForm({ ...pairForm, UnitUId: e.target.value || null })}
            >
              <option value="">— выберите —</option>
              {data.units.map((u) => (
                <option key={u.UId} value={u.UId}>
                  {'  '.repeat(u.Depth ?? 0)}
                  {u.Name}
                </option>
              ))}
            </select>
          </Field>
          <Field label="Технологическая операция" required error={pairErrors.TechnologicalOperationUId}>
            <select
              className={inputClass(pairErrors.TechnologicalOperationUId, 'select')}
              value={pairForm.TechnologicalOperationUId ?? ''}
              onChange={(e) => setPairForm({ ...pairForm, TechnologicalOperationUId: e.target.value || null })}
            >
              <option value="">— выберите —</option>
              {[...data.operations]
                .sort((a, b) => a.Name.localeCompare(b.Name))
                .map((o) => (
                  <option key={o.UId} value={o.UId}>
                    {o.Name}
                  </option>
                ))}
            </select>
          </Field>
          <Field label="Тип" error={pairErrors.Type} hint="Периодическая — окно от поступления до выдачи, параметры по методам расчёта. Фактическая — мгновенная, по событию.">
            <select
              className={inputClass(pairErrors.Type, 'select')}
              value={pairForm.Type}
              onChange={(e) => setPairForm({ ...pairForm, Type: Number(e.target.value) as OperationUnitType })}
            >
              {Object.entries(operationUnitTypeLabels).map(([v, l]) => (
                <option key={v} value={v}>
                  {l}
                </option>
              ))}
            </select>
          </Field>
        </Modal>
      )}
    </>
  );
}
