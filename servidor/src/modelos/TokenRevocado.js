// TokenRevocado.js
// Modelo de la colección revokedTokens: lista de los tokens que se cerraron antes de vencer
// Un JWT sirve hasta su fecha de vencimiento aunque la base de datos no lo tenga guardado
// Para que cerrar sesión lo invalide de inmediato, se guarda aquí su jti y el middleware rechaza los que estén en esta lista

import mongoose from 'mongoose';

const esquemaTokenRevocado = new mongoose.Schema({
    jti: { type: String, required: true, unique: true },        // id del token, no el token completo
    user: { type: mongoose.Schema.Types.ObjectId, ref: 'User', required: true },
    expiresAt: { type: Date, required: true }                   // fecha en que el token habría vencido
}, {
    timestamps: true
});

// Índice TTL: al pasar expiresAt el token ya venció por sí solo, así que MongoDB borra el documento
// El proceso que limpia corre una vez por minuto
esquemaTokenRevocado.index({ expiresAt: 1 }, { expireAfterSeconds: 0 });

// El tercer parámetro es el nombre de la colección
const TokenRevocado = mongoose.model('RevokedToken', esquemaTokenRevocado, 'revokedTokens');

export default TokenRevocado;
