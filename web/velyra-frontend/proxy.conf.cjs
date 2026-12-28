const slug = process.env.VELYRA_TENANT_SLUG || 'academia-vida';
if (!/^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$/.test(slug)) {
  throw new Error('VELYRA_TENANT_SLUG deve ser um slug DNS válido.');
}

const tenantHost = `${slug}.localhost:5282`;
const route = {
  target: 'http://localhost:5282',
  changeOrigin: false,
  secure: false,
  headers: { host: tenantHost },
};

module.exports = { '/api': route, '/Alunos': route };
