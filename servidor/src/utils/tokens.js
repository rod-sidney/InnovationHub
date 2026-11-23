// tokens.js
// Tokens de sesión con JSON Web Token (JWT)
// Un JWT tiene tres partes separadas por puntos: encabezado.datos.firma
// - encabezado y datos van en Base64: cualquiera los puede leer, por eso los datos solo llevan identificadores
// - la firma se calcula con la clave secreta del servidor (JWT_SECRET): si alguien cambia los datos, la firma ya no coincide

import crypto from 'node:crypto';
import jwt from 'jsonwebtoken';

import { config } from '../config/env.js';

// HS256: firma con HMAC-SHA256 y una sola clave secreta que solo conoce el servidor
const ALGORITMO = 'HS256';

// Crea el token de una sesión nueva
// sub (subject) = id del usuario; jti (JWT ID) = id único de este token, sirve para revocarlo al cerrar sesión
// expiresIn agrega exp: la fecha en que vence (las horas de SESSION_HOURS)
export function crearToken(idUsuario) {
    return jwt.sign(
        { sub: String(idUsuario), jti: crypto.randomUUID() },
        config.claveJwt,
        { algorithm: ALGORITMO, expiresIn: `${config.horasSesion}h` }
    );
}

// Comprueba la firma y el vencimiento
// Devuelve los datos del token (sub, jti, iat, exp) o null si fue alterado, ya venció o no es un JWT
// algorithms fija el algoritmo esperado: no se acepta un token que diga venir firmado de otra forma
export function verificarToken(token) {
    try {
        return jwt.verify(token, config.claveJwt, { algorithms: [ALGORITMO] });
    } catch {
        return null;
    }
}