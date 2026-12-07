export function observeVisibility(widget) {
  const refresh = () => {
    if (document.visibilityState === 'visible') {
      return widget.invokeMethodAsync('RefreshPomodoro');
    }
  };
  document.addEventListener('visibilitychange', refresh);
  return {
    dispose: () => document.removeEventListener('visibilitychange', refresh)
  };
}
