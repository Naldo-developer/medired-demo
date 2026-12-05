// Real HTTP integration checks against the running server. No browser or test packages needed.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { DatabaseSync } from 'node:sqlite';

const base = 'http://localhost:5180';
const phase = process.argv[2] || 'initial';
let checks = 0;
function check(condition, label) { assert.ok(condition, label); console.log(`OK ${++checks}: ${label}`); }
const decode = value => value.replace(/&#x([\da-f]+);/gi, (_, n) => String.fromCodePoint(parseInt(n, 16))).replace(/&#(\d+);/g, (_, n) => String.fromCodePoint(+n)).replace(/&amp;/g, '&').replace(/&quot;/g, '"');
function database(query) {
  const db = new DatabaseSync('App_Data/medired.db', { readOnly: true });
  try { return db.prepare(query).all(); } finally { db.close(); }
}
class Session {
  constructor(cookies = {}) { this.cookies = cookies; }
  async request(path, body) {
    const headers = { Cookie: Object.entries(this.cookies).map(([k,v]) => `${k}=${v}`).join('; ') };
    if (body) headers['Content-Type'] = 'application/x-www-form-urlencoded';
    const response = await fetch(base + path, { method: body ? 'POST' : 'GET', headers, body: body ? new URLSearchParams(body) : undefined, redirect: 'manual' });
    for (const cookie of response.headers.getSetCookie()) {
      const first = cookie.split(';')[0], split = first.indexOf('=');
      this.cookies[first.slice(0, split)] = first.slice(split + 1);
    }
    return { status: response.status, location: response.headers.get('location'), html: decode(await response.text()), headers: response.headers };
  }
  token(page) {
    const token = page.html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/);
    assert.ok(token, 'Formulario con token CSRF');
    return token[1];
  }
  async demo(account) {
    const page = await this.request('/Login');
    const result = await this.request('/Login?handler=Demo', { account, __RequestVerificationToken: this.token(page) });
    check(result.status === 302, `Login real por cookies: ${account}`);
  }
  async post(path, fields, pagePath = '/Paciente/Historial') {
    const page = await this.request(pagePath);
    return this.request(path, { ...fields, __RequestVerificationToken: this.token(page) });
  }
}
const scratch = 'tests/.scratch/sessions.json';
let lucia, camila;
if (phase === 'initial') {
  check(database("SELECT count(*) n FROM Users WHERE Role='Paciente'")[0].n === 4, 'Cuatro pacientes ficticios persistidos');
  check(database("SELECT count(*) n FROM Users WHERE Role='Doctor'")[0].n === 3, 'Tres doctores ficticios persistidos');
  check(database('SELECT count(*) n FROM __EFMigrationsHistory')[0].n === 1, 'Base creada mediante migración EF Core');
  check(database('SELECT count(*) n FROM Permissions WHERE MedicalRecordId IN (1,2,3)')[0].n === 0, 'Lucía inicia sin permisos concedidos');
  const anon = new Session();
  const privatePage = await anon.request('/Registros/Detalle/1');
  check(privatePage.status === 302 && new URL(privatePage.location, base).pathname === '/Login', 'Sin sesión no se puede abrir un registro');
  const noCsrf = await anon.request('/Login?handler=Demo', { account: 'lucia' });
  check(noCsrf.status === 400, 'POST sin token CSRF rechazado');
  const wrongLoginPage = await anon.request('/Login');
  const wrongLogin = await anon.request('/Login?handler=Password', {email:'lucia@medired.demo',password:'incorrecta',__RequestVerificationToken:anon.token(wrongLoginPage)});
  check(wrongLogin.status === 200 && wrongLogin.html.includes('no son correctos'), 'Contraseña incorrecta rechazada');
  lucia = new Session(); camila = new Session();
  await lucia.demo('lucia'); await camila.demo('camila');
  const history = await lucia.request('/Paciente/Historial');
  check(history.status === 200 && history.html.includes('Lucía Torres') && history.html.includes('Paciente'), 'Identidad y rol de Lucía visibles');
  const titles = ['Hemograma de control', 'Consulta de medicina general', 'Perfil lipídico'];
  const positions = titles.map(t => history.html.indexOf(t));
  check(positions.every(p => p > 0) && positions[0] < positions[1] && positions[1] < positions[2], 'Tres registros de Lucía por fecha descendente');
  const lab = await lucia.request('/Paciente/Historial?tipo=Laboratorio');
  check(lab.html.includes('Hemograma de control') && lab.html.includes('Perfil lipídico') && !lab.html.includes('Consulta de medicina general'), 'Filtro de laboratorio funcional');
  const initialList = await camila.request('/Doctor/Compartidos');
  check(initialList.html.includes('Mateo Rivas') && !initialList.html.includes('Lucía Torres'), 'Camila inicia con el registro de Mateo y sin los de Lucía');
  const initiallyDenied = await camila.request('/Registros/Detalle/1');
  check(initiallyDenied.status === 403 && !initiallyDenied.html.includes('Hemoglobina') && !initiallyDenied.html.includes('Hemograma de control'), 'URL privada denegada sin filtrar título ni resultados');
  const role = await camila.request('/Paciente/Historial');
  check(role.status === 302 && role.location.includes('/AccesoDenegado'), 'Rol Doctor no puede consultar el portal Paciente');
  const exam = await lucia.request('/Registros/Detalle/1');
  check(exam.status === 200 && exam.html.includes('13,2 g/dL') && exam.html.includes('24 de noviembre de 2026') && exam.html.includes('Clínica Los Olivos'), 'Hemograma con fecha, establecimiento y resultados legibles');
  check(exam.headers.get('cache-control').includes('no-store'), 'Contenido clínico enviado sin caché');
  const otherPatient = await lucia.request('/Registros/Detalle/4');
  check(otherPatient.status === 403 && !otherPatient.html.includes('92 mg/dL'), 'Paciente no puede consultar otro paciente por URL');
  const tamper = await lucia.post('/Registros/Detalle/4?handler=Compartir', {doctorId:'5'});
  check(tamper.status === 403, 'Paciente no puede compartir un registro ajeno');
  const invalidDoctor = await lucia.post('/Registros/Detalle/1?handler=Compartir', {doctorId:'2'});
  check(invalidDoctor.status === 302 && database('SELECT count(*) n FROM Permissions WHERE MedicalRecordId=1')[0].n === 0, 'No se puede otorgar permiso a una cuenta Paciente');
  const docTamper = await camila.post('/Registros/Detalle/1?handler=Compartir', {doctorId:'5'}, '/Doctor/Compartidos');
  check(docTamper.status === 403, 'Doctor no puede concederse acceso por POST');
  const share = await lucia.post('/Registros/Detalle/1?handler=Compartir', {doctorId:'5'});
  check(share.status === 302, 'Lucía comparte solo el hemograma con Camila');
  const confirmation = await lucia.request('/Registros/Detalle/1');
  check(confirmation.html.includes('Registro compartido con Dra. Camila Flores') && confirmation.html.includes('resto de tu historial sigue privado'), 'Confirmación de compartir clara y con alcance explícito');
  await Promise.all([1,2,3].map(() => lucia.post('/Registros/Detalle/1?handler=Compartir', {doctorId:'5'})));
  check(database('SELECT count(*) n FROM Permissions WHERE MedicalRecordId=1 AND DoctorId=5')[0].n === 1, 'Compartir repetida y concurrentemente no duplica permisos');
  check(database("SELECT count(*) n FROM Activities WHERE MedicalRecordId=1 AND Action LIKE 'Compartido%'")[0].n === 1, 'Compartir duplicado tampoco duplica la actividad');
  const sharedList = await camila.request('/Doctor/Compartidos');
  check(sharedList.html.includes('Hemograma de control') && sharedList.html.includes('Lucía Torres') && !sharedList.html.includes('Perfil lipídico') && !sharedList.html.includes('Consulta de medicina general'), 'Camila ve únicamente el registro autorizado de Lucía');
  const doctorExam = await camila.request('/Registros/Detalle/1');
  check(doctorExam.status === 200 && doctorExam.html.includes('13,2 g/dL') && doctorExam.html.includes('Consulta registrada'), 'Camila abre el detalle y se registra la consulta');
  const activity = await lucia.request('/Paciente/Actividad');
  check(activity.html.includes('Dra. Camila Flores abrió el examen') && activity.html.includes('Hemograma de control') && activity.html.includes('Hora local de Lima'), 'Actividad visible a Lucía con doctora, examen y hora local');
  const entry = database("SELECT OccurredAtUtc FROM Activities WHERE Action='Lectura' AND MedicalRecordId=1")[0];
  const local = new Intl.DateTimeFormat('es-PE', {timeZone:'America/Lima',hour:'2-digit',minute:'2-digit',second:'2-digit',hour12:false}).format(new Date(entry.OccurredAtUtc.replace(' ', 'T')+'Z'));
  check(activity.html.includes(local), 'Hora de la actividad convertida desde UTC a America/Lima');
  const blockedOtherExam = await camila.request('/Registros/Detalle/2');
  check(blockedOtherExam.status === 403 && !blockedOtherExam.html.includes('consulta preventiva'), 'Otros registros de Lucía siguen privados');
  fs.mkdirSync('tests/.scratch', {recursive:true});
  fs.writeFileSync(scratch, JSON.stringify({ lucia:lucia.cookies, camila:camila.cookies }));
  console.log(`FASE INICIAL: ${checks} comprobaciones. Reinicia el servidor y ejecuta la fase persist.`);
} else {
  const sessions = JSON.parse(fs.readFileSync(scratch, 'utf8'));
  lucia = new Session(sessions.lucia); camila = new Session(sessions.camila);
  if (phase === 'persist') {
    const sharedList = await camila.request('/Doctor/Compartidos');
    check(sharedList.status === 200 && sharedList.html.includes('Hemograma de control'), 'Sesión y permiso conservados después de reiniciar');
    const activity = await lucia.request('/Paciente/Actividad');
    check(activity.status === 200 && activity.html.includes('Dra. Camila Flores abrió el examen'), 'Sesión y actividad conservadas después de reiniciar');
    const revoke = await lucia.post('/Registros/Detalle/1?handler=Revocar', {doctorId:'5'});
    check(revoke.status === 302, 'Lucía revoca el permiso');
    const patientDetail = await lucia.request('/Registros/Detalle/1');
    check(patientDetail.html.includes('Acceso revocado') && patientDetail.html.includes('13,2 g/dL'), 'Lucía conserva su registro y ve el estado revocado');
    const revokedList = await camila.request('/Doctor/Compartidos');
    check(!revokedList.html.includes('Hemograma de control') && revokedList.html.includes('Mateo Rivas'), 'Al actualizar Camila, el examen desaparece y Mateo sigue disponible');
    const before = database("SELECT count(*) n FROM Activities WHERE Action='Lectura' AND MedicalRecordId=1")[0].n;
    const revokedUrl = await camila.request('/Registros/Detalle/1');
    check(revokedUrl.status === 403 && !revokedUrl.html.includes('Hemoglobina') && !revokedUrl.html.includes('Hemograma de control') && !revokedUrl.html.includes('Lucía Torres'), 'URL anterior responde HTTP 403 sin revelar contenido ni paciente');
    check(database("SELECT count(*) n FROM Activities WHERE Action='Lectura' AND MedicalRecordId=1")[0].n === before, 'Un acceso denegado no se registra como lectura autorizada');
    const dbPermission = database('SELECT RevokedAtUtc FROM Permissions WHERE MedicalRecordId=1 AND DoctorId=5');
    check(dbPermission.length === 1 && dbPermission[0].RevokedAtUtc, 'Revocación persistida sin eliminar el historial del permiso');
    console.log(`FASE PERSISTENCIA Y REVOCACIÓN: ${checks} comprobaciones.`);
  } else if (phase === 'revoked-restart') {
    const page = await camila.request('/Registros/Detalle/1');
    check(page.status === 403 && !page.html.includes('Hemograma de control'), 'El reinicio no reactiva un permiso revocado');
    const activity = await lucia.request('/Paciente/Actividad');
    check(activity.html.includes('Acceso revocado a Dra. Camila Flores'), 'La actividad de revocación sobrevive al reinicio');
    const mateo = new Session();
    const loginPage = await mateo.request('/Login');
    const login = await mateo.request('/Login?handler=Password', {email:'mateo@medired.demo',password:'MediRed2026!',__RequestVerificationToken:mateo.token(loginPage)});
    check(login.status === 302, 'Login por correo y contraseña con hash funcional');
    const mateoHistory = await mateo.request('/Paciente/Historial');
    check(mateoHistory.html.includes('Mateo Rivas') && !mateoHistory.html.includes('Hemograma de control'), 'Otro paciente accede únicamente a su propio historial');
    const fresh = await lucia.request('/Paciente/Historial');
    const logout = await lucia.request('/Logout', {__RequestVerificationToken:lucia.token(fresh)});
    const afterLogout = await lucia.request('/Paciente/Historial');
    check(logout.status === 302 && afterLogout.status === 302 && afterLogout.location.includes('/Login'), 'Cerrar sesión invalida el acceso de esa sesión');
    console.log(`FASE SEGUNDO REINICIO: ${checks} comprobaciones.`);
  } else throw new Error('Fase desconocida: ' + phase);
}
