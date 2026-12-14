const israelDateFormatter = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'Asia/Jerusalem',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});

export function getIsraelDateOnly(timestamp: Date = new Date()): string {
  if (Number.isNaN(timestamp.getTime())) {
    throw new Error('Cannot get the Israel date from an invalid timestamp.');
  }

  const parts = israelDateFormatter.formatToParts(timestamp);
  const year = parts.find((part) => part.type === 'year')?.value;
  const month = parts.find((part) => part.type === 'month')?.value;
  const day = parts.find((part) => part.type === 'day')?.value;

  if (!year || !month || !day) {
    throw new Error('Cannot resolve the current date in Israel.');
  }

  return `${year}-${month}-${day}`;
}
