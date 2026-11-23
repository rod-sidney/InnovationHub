// env.js
// Lee la configuración del servidor desde las variables de entorno
// dotenv copia el contenido del archivo .env dentro de process.env

import dotenv from 'dotenv';

// quiet: true evita que dotenv escriba un mensaje en la consola cada vez que carga el archivo
dotenv.config({ quiet: true });

// Devuelve el valor de una variable obligatoria
// Si falta, el servidor no arranca y dice cuál falta.
function leerObligatoria(nombre) {
    const valor = process.env[nombre];

    if (!valor) {
        throw new Error(`Falta la variable de entorno ${nombre}. Copia .env.example como .env y complétalo.`);
    }

    return valor;
}

// Clave secreta con la que el servidor firma los JWT
// Quien la conozca puede fabricar tokens válidos: por eso vive en .env y se exige que sea larga
function leerClaveJwt() {
    const clave = leerObligatoria('JWT_SECRET');

    if (clave.length < 32) {
        throw new Error('JWT_SECRET debe tener al menos 32 caracteres. Genera una con el comando del README.');
    }

    return clave;
}

export const config = {
    puerto: Number(process.env.PORT) || 3000,
    mongodbUri: leerObligatoria('MONGODB_URI'),
    origenCliente: leerObligatoria('CLIENT_ORIGIN'),
    horasSesion: Number(process.env.SESSION_HOURS) || 8,
    claveJwt: leerClaveJwt()
};