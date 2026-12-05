const key = 'syllabits.theme';

function apply(value) {
  const dark = value === 'dark' || (value === 'system' && matchMedia('(prefers-color-scheme: dark)').matches);
  document.documentElement.classList.toggle('dark', dark);
  document.documentElement.style.colorScheme = dark ? 'dark' : 'light';
}

export function initialize() {
  const value = localStorage.getItem(key) || 'system';
  apply(value);
  return value;
}

export function toggle() {
  const current = localStorage.getItem(key) || 'system';
  const next = current === 'dark' ? 'light' : 'dark';
  localStorage.setItem(key, next);
  apply(next);
  return next;
}
