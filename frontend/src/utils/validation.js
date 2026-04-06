export const validateCodigoPostal = (cp) => {
    if (!cp) return false;
    const cpDigits = cp.replace(/\D/g, '');
    return /^\d{7}$/.test(cpDigits);
};
