// The terrain engine solves arm clearance in actor space. This module only
// reads the composed skin joints and writes their corrected rotations.
(function (root) {
    'use strict';

    function bind(B, skeleton, correct) {
        const joint = name => skeleton.bones.find(bone => bone.name === name).getTransformNode();
        const torso = [joint('spine_01'), joint('spine_03')];
        const arms = ['l', 'r'].map(side => {
            const [upper, forearm, wrist, palm] = ['upperarm_', 'lowerarm_', 'hand_', 'middle_01_'].map(name => joint(name + side));
            return { points: [upper, forearm, wrist, palm], rotated: [upper, forearm, wrist], hand: new B.Quaternion() };
        });
        const frame = new Float64Array(46);
        const actor = new B.Matrix(), toParent = new B.Matrix(), desired = new B.Matrix();
        const current = new B.Quaternion(), scale = new B.Vector3(), position = new B.Vector3();

        const read = (node, inverse) => node.computeWorldMatrix(true).multiplyToRef(inverse, actor);
        const readPosition = (node, inverse, offset) => read(node, inverse).getTranslationToRef(position).toArray(frame, offset);
        const readRotation = (node, inverse, rotation) => read(node, inverse).decompose(undefined, rotation);
        function write(node, rotation, world, inverse) {
            read(node, inverse).decompose(scale, undefined, position);
            B.Matrix.ComposeToRef(scale, rotation, position, desired);
            node.parent.computeWorldMatrix(true).invertToRef(toParent);
            desired.multiplyToRef(world, actor);
            actor.multiplyToRef(toParent, desired);
            desired.decompose(undefined, node.rotationQuaternion, undefined);
        }

        return (world, inverse) => {
            torso.forEach((node, index) => readPosition(node, inverse, index * 3));
            arms.forEach(({ points, rotated, hand }, index) => {
                const offset = 6 + index * 20;
                points.forEach((node, point) => readPosition(node, inverse, offset + point * 3));
                for (let i = 0; i < 2; i++) {
                    readRotation(rotated[i], inverse, current);
                    current.toArray(frame, offset + 12 + i * 4);
                }
                readRotation(rotated[2], inverse, hand);
            });
            const result = correct(frame);
            if (!(result[0] || result[1] || result[2] || result[3])) return;
            arms.forEach(({ rotated, hand }, index) => {
                for (let i = 0; i < 2; i++) {
                    const offset = index * 8 + i * 4;
                    current.set(result[offset], result[offset + 1], result[offset + 2], result[offset + 3]);
                    write(rotated[i], current, world, inverse);
                }
                write(rotated[2], hand, world, inverse);
            });
        };
    }
    root.UltimaArmClearance = { bind };
})(globalThis);
