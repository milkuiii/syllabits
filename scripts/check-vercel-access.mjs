const { VERCEL_TOKEN: token, VERCEL_ORG_ID: orgId, VERCEL_PROJECT_ID: projectId } = process.env;
const api = 'https://api.vercel.com';
const knownCodes = new Set(['forbidden', 'team_unauthorized', 'not_found', 'unauthorized', 'invalid_token']);

async function check(label, url, matchesTarget) {
  try {
    const response = await fetch(url, {
      headers: { Authorization: 'Bearer ' + token },
      redirect: 'error',
      signal: AbortSignal.timeout(15000),
    });
    const payload = await response.json().catch(() => null);
    if (!response.ok) {
      const error = payload?.error;
      const code = error?.invalidToken || error?.missingToken ? 'invalid_token' : error?.code;
      const status = 'HTTP ' + response.status + (knownCodes.has(code) ? ' (' + code + ')' : '');
      console.error(label + ' failed: ' + status);
      return false;
    }
    if (!payload || !matchesTarget(payload)) {
      console.error(label + ' could not confirm the configured ID.');
      return false;
    }
    console.log(label + ' passed (HTTP ' + response.status + ').');
    return true;
  } catch {
    console.error(label + ' failed: network request to the Vercel API failed.');
    return false;
  }
}

if (!token || !orgId || !projectId) {
  console.error('Vercel access check requires VERCEL_TOKEN, VERCEL_ORG_ID, and VERCEL_PROJECT_ID.');
  process.exitCode = 1;
} else {
  const team = orgId.startsWith('team_');
  const project = new URL('/v9/projects/' + encodeURIComponent(projectId), api);
  if (team) project.searchParams.set('teamId', orgId);

  const results = await Promise.all([
    team
      ? check('Vercel team lookup', new URL('/teams/' + encodeURIComponent(orgId), api), body => body.id === orgId)
      : check('Vercel owner lookup', new URL('/v2/user', api), body => body.user?.id === orgId),
    check('Vercel project lookup', project, body => body.id === projectId),
  ]);
  if (results.includes(false)) process.exitCode = 1;
}
