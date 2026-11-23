// autenticacion.servicio.js
// Registro, inicio y cierre de sesión
// Las contraseñas se guardan con bcrypt, un hash lento y con sal
// aunque lea la base de datos, no puede saber la contraseña original
// La sesión es un JWT firmado (utils/tokens.js): iniciar sesión no guarda nada en la base de datos

import bcrypt from 'bcryptjs';

import Usuario from '../modelos/Usuario.js';
import TokenRevocado from '../modelos/TokenRevocado.js';
import { ErrorApi } from '../utils/ErrorApi.js';
import { crearToken } from '../utils/tokens.js';
import { aUsuario } from '../utils/representaciones.js';

// Rondas de bcrypt: cada ronda más duplica
const RONDAS_BCRYPT = 10;

export async function registrarUsuario(datos) {
    // unique correo
    const existe = await Usuario.exists({ email: datos.email });
    if (existe) {
        throw new ErrorApi(409, 'EMAIL_TAKEN', 'El correo ya pertenece a otra cuenta.');
    }

    const passwordHash = await bcrypt.hash(datos.password, RONDAS_BCRYPT);

    let usuario;
    try {
        usuario = await Usuario.create({
            firstName: datos.firstName,
            lastName: datos.lastName,
            secondLastName: datos.secondLastName,
            email: datos.email,
            passwordHash,
            memberType: datos.memberType,
            career: datos.career,
            photo: datos.photo,
            role: 'user',        // nadie puede registrarse como administrador
            status: 'active'
        });
    } catch (error) {
        // Si dos registros con el mismo correo llegan a la vez, el índice único detiene el segundo
        if (error.code === 11000) {
            throw new ErrorApi(409, 'EMAIL_TAKEN', 'El correo ya pertenece a otra cuenta.');
        }
        throw error;
    }

    const token = crearToken(usuario._id);
    return { token, user: aUsuario(usuario, true) };
}

export async function autenticarUsuario({ email, password }) {
    // '+passwordHash' pide el campo que el modelo oculta por defecto (select: false)
    const usuario = await Usuario.findOne({ email }).select('+passwordHash').populate('skills.skill');

    // bcrypt.compare calcula el hash de la contraseña recibida con la sal guardada y los compara
    const coincide = usuario ? await bcrypt.compare(password, usuario.passwordHash) : false;

    // El mismo mensaje si falla el correo o la contraseña, no se revela qué cuentas existen
    if (!coincide) {
        throw new ErrorApi(401, 'INVALID_CREDENTIALS', 'El correo o la contraseña no son correctos.');
    }

    // solo las cuentas activas pueden usar la plataforma
    if (usuario.status !== 'active') {
        throw new ErrorApi(403, 'ACCOUNT_INACTIVE', 'La cuenta está inactiva.');
    }

    const token = crearToken(usuario._id);
    return { token, user: aUsuario(usuario, true) };
}

// Cierra la sesión: guarda el jti del token en la lista de revocados hasta la fecha en que habría vencido
// Desde ese momento el middleware rechaza ese token, aunque su firma siga siendo válida
export async function revocarToken(datosToken) {
    try {
        await TokenRevocado.create({
            jti: datosToken.jti,
            user: datosToken.sub,
            expiresAt: new Date(datosToken.exp * 1000)   // exp viene en segundos y Date usa milisegundos
        });
    } catch (error) {
        // Si llegan dos cierres de sesión con el mismo token a la vez, el índice único detiene el segundo:
        // el token ya quedó revocado, así que no es un error
        if (error.code !== 11000) {
            throw error;
        }
    }
}

// Perfil del usuario de la sesión, con el nombre de sus competencias
export async function perfilDeSesion(usuario) {
    await usuario.populate('skills.skill');
    return aUsuario(usuario, true);
}