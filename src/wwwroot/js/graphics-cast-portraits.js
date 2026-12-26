// Decode optional face crops on the browser side. The renderer receives only the supported numeric measurements.
const pngPrefix = 'data:image/png;base64,';

function checkedCrop(value) {
    if (typeof value !== 'string' || value.length > 65536 || !value.startsWith(pngPrefix)) return null;
    try {
        const header = atob(value.slice(pngPrefix.length, pngPrefix.length + 32));
        if (header.length !== 24 || header.slice(0, 8) !== '\x89PNG\r\n\x1a\n' || header.slice(12, 16) !== 'IHDR') return null;
        const size = i => header.charCodeAt(i) * 16777216 + header.charCodeAt(i + 1) * 65536 +
            header.charCodeAt(i + 2) * 256 + header.charCodeAt(i + 3);
        return size(16) > 0 && size(16) <= 512 && size(20) > 0 && size(20) <= 512 ? value : null;
    } catch { return null; }
}

export async function castPortraits(snapshot, analyze) {
    if (!Array.isArray(snapshot?.characters)) return snapshot ?? null;
    const characters = await Promise.all(snapshot.characters.slice(0, 48).map(async character => {
        const profile = character?.profile;
        if (!profile || typeof profile !== 'object' || profile.face === undefined) return character;
        const { face: crop, ...appearance } = profile;
        const face = checkedCrop(crop);
        if (!face || typeof analyze !== 'function') return { ...character, profile: appearance };
        try {
            const { features = {}, longHair, hair, glasses } = await analyze(face);
            const hairColor = hair ? (hair[0] << 16) | (hair[1] << 8) | hair[2] : undefined;
            return { ...character, profile: {
                ...appearance, hairColor: Number.isInteger(appearance.hairColor) &&
                    appearance.hairColor >= 0 && appearance.hairColor <= 0xffffff ? appearance.hairColor : hairColor,
                hairStyle: ['short', 'bob'].includes(appearance.hairStyle) ? appearance.hairStyle
                    : longHair ? 'bob' : hair ? 'short' : undefined,
                eyewear: ['glasses', 'none'].includes(appearance.eyewear) ? appearance.eyewear
                    : glasses ? 'glasses' : undefined,
                features: { jawWidth: features.jawWidth, noseWidth: features.noseWidth, lipFullness: features.lipFullness, ...appearance.features }
            } };
        } catch { return { ...character, profile: appearance }; }
    }));
    return { ...snapshot, characters };
}
