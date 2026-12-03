import overviewUrl from '../../../doc/presentation/stage-two/overview.svg';

export function OverviewPage() {
  return (
    <img
      className="overview-diagram"
      src={overviewUrl}
      width={1920}
      height={1080}
      alt="Схема непрерывной записи данных производства. TS.Net получает данные от ПЛК и других устройств, сохраняет их и предоставляет инженерам, другим системам и ATISSA."
    />
  );
}
