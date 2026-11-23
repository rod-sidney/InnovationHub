// autenticacion.js
// Identifica al usuario de cada petición con el encabezado Authorization: Bearer <token>
// El token es un JWT: se revisa la firma y el vencimiento, que no esté en la lista de tokens revocados (sesión cerrada)
// y que su usuario exista. Si todo está bien, deja al usuario en req.usuario para que los controladores y servicios sepan quién hace la petición.

import Usuario from '../modelos/Usuario.js';
import TokenRevocado from '../modelos/TokenRevocado.js';
import { ErrorApi } from '../utils/ErrorApi.js';
import { verificarToken } from '../utils/tokens.js';

// Devuelve { usuario, datosToken } si la petición trae un token válido, o null si no
async function leerSesion(req) {
    const encabezado = req.headers.authorization || '';
    const [esquema, token] = encabezado.split(' ');

    if (esquema !== 'Bearer' || !token) {
        return null;
    }

    // 1. Firma y vencimiento: un token alterado, vencido o que no es un JWT da null
    const datosToken = verificarToken(token);
    if (!datosToken || !datosToken.sub || !datosToken.jti) {
        return null;
    }

    // 2. Sesión cerrada: la firma sigue siendo válida, pero su jti está en la lista de revocados
    const revocado = await TokenRevocado.exists({ jti: datosToken.jti });
    if (revocado) {
        return null;
    }

    // 3. El usuario del token (sub) tiene que seguir existiendo
    const usuario = await Usuario.findById(datosToken.sub);
    if (!usuario) {
        return null;
    }

    return { usuario, datosToken };
}

// Para las rutas que exigen sesión (columna "Sesión" contrato)
export async function requerirSesion(req, res, next) {
    const sesion = await leerSesion(req);

    if (!sesion) {
        throw new ErrorApi(401, 'UNAUTHENTICATED', 'Debes iniciar sesión para continuar.');
    }

    // una cuenta inactiva no puede operar
    if (sesion.usuario.status !== 'active') {
        throw new ErrorApi(403, 'ACCOUNT_INACTIVE', 'La cuenta está inactiva.');
    }

    req.usuario = sesion.usuario;
    req.token = sesion.datosToken;   // jti y exp: los usa el cierre de sesión
    next();
}

// Para las rutas que funcionan con o sin sesión (columna "Opcional")
// si no hay una sesión válida, la petición sigue como visitante (req.usuario = null)
export async function sesionOpcional(req, res, next) {
    const sesion = await leerSesion(req);
    req.usuario = sesion && sesion.usuario.status === 'active' ? sesion.usuario : null;
    next();
}

// Va después de requerirSesion en las rutas que solo puede usar un administrador
export function requerirAdministrador(req, res, next) {
    if (req.usuario.role !== 'admin') {
        throw new ErrorApi(403, 'FORBIDDEN', 'Solo un administrador puede realizar esta operación.');
    }

    next();
}