export function selectedText(element) {
  const start = element.selectionStart || 0;
  const end = element.selectionEnd || 0;
  return element.value.substring(start, end).trim();
}
