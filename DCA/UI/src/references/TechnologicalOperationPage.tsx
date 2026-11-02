import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { EMPTY_UID, errorText, type SavingResult } from '../api/client';
import { technologicalOperationApi, type TechnologicalOperation } from '../api/technologicalOperation';
import { technologicalParameterApi, type TechnologicalParameter } from '../api/technologicalParameter';
import { calcMethodApi, operationParameterApi, type CalcMethod, type OperationParameter } from '../api/technology';
import { Skeleton } from '../ui/common';
import { useConfirm } from '../ui/confirm';
import { IconCog, IconGauge, IconPencil, IconPlus, IconTrash } from '../ui/icons';
import { PageHeader } from '../ui/Layout';
import { Field, Modal } from '../ui/Modal';
import { inputClass } from '../ui/ReferencePage';
import { useToast } from '../ui/toast';

interface Data {
  operations: TechnologicalOperation[];
  parameters: TechnologicalParameter[];
  links: OperationParameter[];
  methods: CalcMethod[];
}

const savingErrors = (r: SavingResult) => Object.values(r.ValidationErrors ?? {}).join('; ') || r.Message || 'Не сохранено';

const byMnemoCode = (a: { MnemoCode: string }, b: { MnemoCode: string }) => a.MnemoCode.localeCompare(b.MnemoCode);

/** Технологические операции и их параметры: связь «операция + параметр». */
export function TechnologicalOperationPage() {
  const toast = useToast();
  const confirm = useConfirm();
  const [data, setData] = useState<Data | null>(null);
  const [params, setParams] = useSearchParams();
  const [form, setForm] = useState<TechnologicalOperation | null>(null);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [newParameter, setNewParameter] = useState('');

  const load = useCallback(async () => {
    try {
      const [operations, parameters, links, methods] = await Promise.all([
        technologicalOperationApi.list(),
        technologicalParameterApi.list(),
        operationParameterApi.list(),
        calcMethodApi.list(),
      ]);
      setData({ operations: operations.sort(byMnemoCode), parameters: parameters.sort(byMnemoCode), links, methods });
    } catch (e) {
      toast.error(errorText(e));
    }
  }, [toast]);

  useEffect(() => {
    void load();
  }, [load]);

  const parameterById = useMemo(() => new Map((data?.parameters ?? []).map((p) => [p.UId, p])), [data]);

  const selected = data?.operations.find((o) => o.UId === params.get('operation')) ?? null;
  const select = (uid: string | null) => setParams(uid ? { operation: uid } : {}, { replace: true });

  const linksOf = (operationUId: string) => (data?.links ?? []).filter((l) => l.TechnologicalOperationUId === operationUId);

  const selectedLinks = useMemo(
    () =>
      selected
        ? linksOf(selected.UId).sort((a, b) =>
            (parameterById.get(a.TechnologicalParameterUId ?? '')?.MnemoCode ?? '').localeCompare(
              parameterById.get(b.TechnologicalParameterUId ?? '')?.MnemoCode ?? '',
            ),
          )
        : [],
    [selected, data, parameterById],
  );

  const freeParameters = (data?.parameters ?? []).filter(
    (p) => !selectedLinks.some((l) => l.TechnologicalParameterUId === p.UId),
  );

  // ---------- Операции ----------

  function openForm(operation: TechnologicalOperation | null) {
    setForm(operation ? { ...operation } : { UId: EMPTY_UID, MnemoCode: '', Name: '' });
    setErrors({});
  }

  async function saveOperation() {
    if (!form) return;
    try {
      const result = await technologicalOperationApi.save(form);
      if (!result.IsSuccess) {
        setErrors(result.ValidationErrors ?? {});
        if (result.Message) toast.error(result.Message);
        return;
      }
      toast.success(`«${form.Name}» сохранена`);
      setForm(null);
      await load();
      select(result.UId);
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function removeOperation(operation: TechnologicalOperation) {
    const ok = await confirm({
      title: 'Удалить операцию?',
      text: <>«{operation.Name}» будет удалена без возможности восстановления.</>,
      confirmText: 'Удалить',
      danger: true,
    });
    if (!ok) return;
    try {
      const result = await technologicalOperationApi.remove(operation.UId);
      if (!result.IsSuccess) {
        toast.error(result.Message ?? 'Не удалось удалить');
        return;
      }
      toast.success(`«${operation.Name}» удалена`);
      select(null);
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  // ---------- Параметры операции ----------

  async function addParameter() {
    if (!selected || !newParameter) return;
    try {
      const result = await operationParameterApi.save({
        UId: EMPTY_UID,
        TechnologicalOperationUId: selected.UId,
        TechnologicalParameterUId: newParameter,
      });
      if (!result.IsSuccess) {
        toast.error(savingErrors(result));
        return;
      }
      setNewParameter('');
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  async function removeParameter(link: OperationParameter) {
    const parameter = parameterById.get(link.TechnologicalParameterUId ?? '');
    const methods = (data?.methods ?? []).filter(
      (m) =>
        m.TechnologicalOperationUId === link.TechnologicalOperationUId &&
        m.TechnologicalParameterUId === link.TechnologicalParameterUId,
    ).length;
    const ok = await confirm({
      title: 'Убрать параметр из операции?',
      text:
        methods > 0 ? (
          <>
            «{parameter?.Name}» будет убран из операции вместе с методами расчёта на подразделениях ({methods}).
          </>
        ) : (
          <>«{parameter?.Name}» будет убран из операции.</>
        ),
      confirmText: 'Убрать',
      danger: true,
    });
    if (!ok) return;
    try {
      await operationParameterApi.removeWithCalcMethods(link.UId);
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  // ---------- Разметка ----------

  return (
    <>
      <PageHeader
        section="Справочники"
        title="Технологические операции"
        subtitle="Что делают с изделием на участке и какие параметры у операции измеряют."
        actions={
          <button className="btn btn-primary" disabled={!data} onClick={() => openForm(null)}>
            <IconPlus /> Добавить операцию
          </button>
        }
      />

      <div className="split">
        <div className="card pane-list">
          {!data ? (
            <Skeleton />
          ) : data.operations.length === 0 ? (
            <div className="empty">
              <div className="empty-icon">
                <IconCog size={22} />
              </div>
              <div className="empty-title">Операций пока нет</div>
              <div>Добавьте первую — например, «Нагрев».</div>
            </div>
          ) : (
            data.operations.map((o) => (
              <button
                key={o.UId}
                className={`pair-item${o.UId === selected?.UId ? ' active' : ''}`}
                onClick={() => select(o.UId)}
              >
                <IconCog />
                <span className="pair-name">{o.Name}</span>
                <span className="pair-count">{linksOf(o.UId).length}</span>
              </button>
            ))
          )}
        </div>

        <div className="card pane-detail">
          {!selected ? (
            <div className="empty">
              <div className="empty-icon">
                <IconGauge size={22} />
              </div>
              <div className="empty-title">Выберите операцию слева</div>
              <div>Здесь появятся её параметры.</div>
            </div>
          ) : (
            <>
              <div className="detail-header">
                <div>
                  <div className="breadcrumb">
                    <span className="tag">{selected.MnemoCode}</span>
                  </div>
                  <h2>{selected.Name}</h2>
                </div>
                <div className="detail-actions">
                  <button className="icon-btn" title="Изменить операцию" onClick={() => openForm(selected)}>
                    <IconPencil />
                  </button>
                  <button className="icon-btn danger" title="Удалить операцию" onClick={() => removeOperation(selected)}>
                    <IconTrash />
                  </button>
                </div>
              </div>

              <table className="table">
                <thead>
                  <tr>
                    <th>Параметр</th>
                    <th>Ед. изм.</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {selectedLinks.map((l) => {
                    const p = parameterById.get(l.TechnologicalParameterUId ?? '');
                    return (
                      <tr key={l.UId}>
                        <td>
                          <span className="tag">{p?.MnemoCode ?? '?'}</span> {p?.Name}
                        </td>
                        <td className="symbol">{p?.UnitMeasureShortName ?? <span className="muted">—</span>}</td>
                        <td className="actions">
                          <button className="icon-btn danger" title="Убрать параметр" onClick={() => removeParameter(l)}>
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
                        value={newParameter}
                        disabled={freeParameters.length === 0}
                        onChange={(e) => setNewParameter(e.target.value)}
                      >
                        <option value="">
                          {data!.parameters.length === 0
                            ? 'Параметров нет — заведите их в справочнике'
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
                    <td className="add-cell">
                      <button className="btn btn-primary compact" disabled={!newParameter} onClick={addParameter}>
                        <IconPlus />
                      </button>
                    </td>
                  </tr>
                </tbody>
              </table>
              <div className="detail-hint">
                Методы расчёта параметров задаются на экране «Технология» — для операции на конкретном подразделении.
              </div>
            </>
          )}
        </div>
      </div>

      {form && (
        <Modal
          title={form.UId === EMPTY_UID ? 'Новая операция' : form.Name}
          subtitle={form.UId === EMPTY_UID ? 'Технологические операции' : `Изменение · ${form.MnemoCode}`}
          submitText={form.UId === EMPTY_UID ? 'Создать' : 'Сохранить'}
          onClose={() => setForm(null)}
          onSubmit={saveOperation}
        >
          <Field label="Мнемокод" required error={errors.MnemoCode} hint="Например, HEATING">
            <input
              className={inputClass(errors.MnemoCode, 'mono')}
              autoFocus
              value={form.MnemoCode}
              onChange={(e) => setForm({ ...form, MnemoCode: e.target.value.toUpperCase() })}
            />
          </Field>
          <Field label="Наименование" required error={errors.Name}>
            <input
              className={inputClass(errors.Name)}
              placeholder="Нагрев"
              value={form.Name}
              onChange={(e) => setForm({ ...form, Name: e.target.value })}
            />
          </Field>
        </Modal>
      )}
    </>
  );
}
