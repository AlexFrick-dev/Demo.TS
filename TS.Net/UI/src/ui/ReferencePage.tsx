import { Fragment, useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { EMPTY_UID, errorText, type ReferenceApi } from '../api/client';
import { matches, pluralRecords, Skeleton } from './common';
import { useConfirm } from './confirm';
import { IconPencil, IconPlus, IconSearch, IconTrash } from './icons';
import { PageHeader } from './Layout';
import { Modal } from './Modal';
import { useToast } from './toast';

type Entity = { UId: string };

export interface Column<T> {
  header: string;
  render: (item: T) => ReactNode;
  /** Числовая колонка: выравнивание вправо, табличные цифры. */
  numeric?: boolean;
  /** Ширина по содержимому: ключи, иконки. */
  shrink?: boolean;
  className?: string;
}

export interface FormContext<T, X> {
  form: T;
  setField: <K extends keyof T>(key: K, value: T[K]) => void;
  /** Ошибки валидации по имени поля DTO. */
  errors: Record<string, string>;
  isNew: boolean;
  /** Все записи справочника — например, для выбора родителя. */
  items: T[];
  /** Доп. данные страницы — например, списки для выпадающих полей. */
  extra: X;
}

/** Род существительного — для «сохранена/сохранён/сохранено». */
type Gender = 'm' | 'f' | 'n';

export interface ReferencePageProps<T extends Entity, X> {
  api: ReferenceApi<T>;
  title: string;
  subtitle?: string;
  icon: ReactNode;
  /** Название записи: «единица», «параметр». */
  noun: string;
  gender: Gender;
  /** Заголовок попапа создания: «Новая единица». */
  newTitle: string;
  emptyHint: string;
  emptyItem: () => T;
  columns: Column<T>[];
  /** Поля, по которым ищет строка поиска. */
  searchBy: (item: T) => (string | number | null | undefined)[];
  sort?: (a: T, b: T) => number;
  /** Своя раскладка списка вместо sort — например, обход дерева. */
  arrange?: (items: T[]) => T[];
  /** Отображаемое имя записи — в заголовках и тостах. */
  nameOf: (item: T) => string;
  /** Подзаголовок попапа изменения: мнемокод и т. п. */
  captionOf?: (item: T) => string;
  renderForm: (ctx: FormContext<T, X>) => ReactNode;
  loadExtra?: () => Promise<X>;
  /** Почему нельзя добавить запись (нет зависимых данных); null — можно. */
  addBlockedReason?: (extra: X) => string | null;
  /** Дополнительный отбор записей поверх поиска — например, по узлу дерева. Передавать стабильной ссылкой. */
  filter?: (item: T) => boolean;
  /** Заглушка вместо списка, пока строка поиска пуста, — например, «выберите узел дерева»; поиск идёт по всем записям. */
  placeholder?: ReactNode;
  /** Панель слева от списка — например, дерево. */
  aside?: (items: T[]) => ReactNode;
  /** Класс раскладки с панелью — своя ширина панели. */
  splitClassName?: string;
  /** Дополнительный класс таблицы — своя раскладка колонок. */
  tableClassName?: string;
  /** Кнопки шапки перед «Добавить». */
  actions?: ReactNode;
}

const ending: Record<Gender, string> = { m: '', f: 'а', n: 'о' };

/** Каркас страницы справочника: список, поиск, попап формы, удаление с подтверждением. */
export function ReferencePage<T extends Entity, X = undefined>(props: ReferencePageProps<T, X>) {
  const { api, noun, gender, nameOf } = props;
  const toast = useToast();
  const confirm = useConfirm();

  // Пропсы-функции страницы часто встроенные лямбды: читаем через ref, чтобы load не пересоздавался.
  const propsRef = useRef(props);
  propsRef.current = props;

  const [items, setItems] = useState<T[] | null>(null);
  const [extra, setExtra] = useState<X>(undefined as X);
  const [query, setQuery] = useState('');
  const [form, setForm] = useState<T | null>(null);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    const { loadExtra, sort, arrange } = propsRef.current;
    try {
      const [list, more] = await Promise.all([api.list(), loadExtra ? loadExtra() : Promise.resolve(undefined as X)]);
      setItems(arrange ? arrange(list) : sort ? [...list].sort(sort) : list);
      setExtra(more);
    } catch (e) {
      setItems([]);
      toast.error(errorText(e));
    }
  }, [api, toast]);

  useEffect(() => {
    void load();
  }, [load]);

  const filtered = useMemo(
    () =>
      items?.filter((x) => (!props.filter || props.filter(x)) && matches(query, ...propsRef.current.searchBy(x))) ?? null,
    [items, query, props.filter],
  );

  const blocked = items !== null && props.addBlockedReason ? props.addBlockedReason(extra) : null;

  function open(item: T | null) {
    setForm(item ? { ...item } : props.emptyItem());
    setErrors({});
  }

  const close = useCallback(() => setForm(null), []);

  async function save() {
    if (!form) return;
    setBusy(true);
    try {
      const result = await api.save(form);
      if (result.IsSuccess) {
        toast.success(`«${nameOf(form)}» сохранен${ending[gender]}`);
        setForm(null);
        await load();
      } else {
        setErrors(result.ValidationErrors ?? {});
        if (result.Message) toast.error(result.Message);
      }
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  async function remove(item: T) {
    const ok = await confirm({
      title: `Удалить ${noun}?`,
      text: (
        <>
          «{nameOf(item)}» будет удален{ending[gender]} без возможности восстановления.
        </>
      ),
      confirmText: 'Удалить',
      danger: true,
    });
    if (!ok) return;
    try {
      const result = await api.remove(item.UId);
      if (result.IsSuccess) toast.success(`«${nameOf(item)}» удален${ending[gender]}`);
      else toast.error(result.Message ?? 'Не удалось удалить');
      await load();
    } catch (e) {
      toast.error(errorText(e));
    }
  }

  const isNew = form?.UId === EMPTY_UID;
  const setField = <K extends keyof T>(key: K, value: T[K]) => setForm((f) => (f ? { ...f, [key]: value } : f));

  function row(item: T) {
    return (
      <tr onDoubleClick={() => open(item)}>
        {props.columns.map((c) => (
          <td key={c.header} className={cellClass(c, c.className)}>
            {c.render(item)}
          </td>
        ))}
        <td className="actions">
          <button className="icon-btn" title="Изменить" onClick={() => open(item)}>
            <IconPencil />
          </button>
          <button className="icon-btn danger" title="Удалить" onClick={() => remove(item)}>
            <IconTrash />
          </button>
        </td>
      </tr>
    );
  }

  return (
    <>
      <PageHeader
        section="Справочники"
        title={props.title}
        subtitle={props.subtitle}
        actions={
          <div className="header-actions">
            {props.actions}
            <button className="btn btn-primary" onClick={() => open(null)} disabled={!!blocked} title={blocked ?? undefined}>
              <IconPlus /> Добавить
            </button>
          </div>
        }
      />

      {blocked && <div className="notice">{blocked}</div>}

      <div className={props.aside ? ['split', props.splitClassName].filter(Boolean).join(' ') : undefined}>
        {props.aside && props.aside(items ?? [])}

        <div className={props.aside ? 'card scroll-list' : 'card'}>
          <div className="card-toolbar">
            <div className="search">
              <IconSearch />
              <input className="input" placeholder="Поиск" value={query} onChange={(e) => setQuery(e.target.value)} />
            </div>
            {filtered && <span className="count">{pluralRecords(filtered.length)}</span>}
          </div>

          {items === null ? (
            <Skeleton />
          ) : items.length === 0 ? (
            <div className="empty">
              <div className="empty-icon">{props.icon}</div>
              <div className="empty-title">Записей пока нет</div>
              <div>{props.emptyHint}</div>
              {!blocked && (
                <button className="btn btn-primary" onClick={() => open(null)}>
                  <IconPlus /> Добавить
                </button>
              )}
            </div>
          ) : props.placeholder && !query ? (
            props.placeholder
          ) : filtered!.length === 0 ? (
            <div className="empty">
              <div className="empty-title">Ничего не найдено</div>
              <div>Попробуйте другой запрос.</div>
            </div>
          ) : (
            <div className="table-scroll">
            <table className={['table', props.tableClassName].filter(Boolean).join(' ')}>
              <thead>
                <tr>
                  {props.columns.map((c) => (
                    <th key={c.header} className={cellClass(c)}>
                      {c.header}
                    </th>
                  ))}
                  <th />
                </tr>
              </thead>
              <tbody>
                {filtered!.map((item) => (
                  <Fragment key={item.UId}>{row(item)}</Fragment>
                ))}
              </tbody>
            </table>
            </div>
          )}
        </div>
      </div>

      {form && (
        <Modal
          title={isNew ? props.newTitle : nameOf(form)}
          subtitle={isNew ? props.title : `Изменение${props.captionOf ? ` · ${props.captionOf(form)}` : ''}`}
          submitText={isNew ? 'Создать' : 'Сохранить'}
          busy={busy}
          onClose={close}
          onSubmit={save}
        >
          {props.renderForm({ form, setField, errors, isNew, items: items ?? [], extra })}
        </Modal>
      )}
    </>
  );
}

/** Класс поля ввода с подсветкой ошибки. */
export function inputClass(error: string | undefined, ...extra: string[]) {
  return ['input', ...extra, error && 'invalid'].filter(Boolean).join(' ');
}

function cellClass<T>(c: Column<T>, ...extra: (string | undefined)[]) {
  return [c.numeric && 'num', c.shrink && 'shrink', ...extra].filter(Boolean).join(' ') || undefined;
}
