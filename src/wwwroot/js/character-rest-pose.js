(function (root) {
    'use strict';

    // The engine solves the supine fit (PlayerRestFit in C#). This module reads the joint
    // positions, then writes the returned world rotations, in order, and the visual offset.
    // engine: { joints: string[], segments: int[], solve(input) => Float64Array }.
    function bind(BABYLON, skeleton, visual, actor, engine) {
        const joint = name => skeleton.bones.find(bone => bone.name === name)?.getTransformNode();
        const nodes = engine.joints.map(joint);
        if (nodes.some(node => !node?.rotationQuaternion)) throw new Error('Missing supine fit joint');
        // The engine returns an Int32Array, whose map would coerce the nodes to numbers.
        const segments = Array.from(engine.segments, index => nodes[index]);
        const head = joint('head'), neck = joint('neck_01');
        const hands = [joint('hand_l'), joint('hand_r')];
        const neckRest = neck.rotationQuaternion.clone();
        const input = new Float64Array(nodes.length * 3 + 8);
        const point = new BABYLON.Vector3(), turn = new BABYLON.Quaternion();
        const rotation = new BABYLON.Matrix(), desired = new BABYLON.Matrix(), inverse = new BABYLON.Matrix();
        const headWorld = new BABYLON.Matrix();

        function rotate(node, output, offset) {
            turn.set(output[offset], output[offset + 1], output[offset + 2], output[offset + 3]);
            BABYLON.Matrix.FromQuaternionToRef(turn, rotation);
            node.computeWorldMatrix(true).multiplyToRef(rotation, desired);
            node.parent.computeWorldMatrix(true).invertToRef(inverse);
            desired.multiplyToRef(inverse, desired);
            desired.decompose(undefined, node.rotationQuaternion, undefined);
        }

        function apply(weight, support, yaw) {
            if (weight <= .001) return;
            for (let i = 0; i < nodes.length; i++) {
                nodes[i].computeWorldMatrix(true).getTranslationToRef(point).toArray(input, i * 3);
            }
            const extras = nodes.length * 3;
            input[extras] = yaw + actor.rotation.y;
            input[extras + 1] = weight;
            input[extras + 2] = actor.position.x;
            input[extras + 3] = actor.position.y;
            input[extras + 4] = actor.position.z;
            input[extras + 5] = actor.rotation.y;
            input[extras + 6] = support;
            input[extras + 7] = visual.scaling.y;
            const output = engine.solve(input);
            // Preserve the face-up head orientation while shaping the supporting neck.
            headWorld.copyFrom(head.computeWorldMatrix(true));
            let offset = 0;
            for (const node of segments) { rotate(node, output, offset); offset += 4; }
            head.parent.computeWorldMatrix(true).invertToRef(inverse);
            headWorld.multiplyToRef(inverse, desired);
            desired.decompose(undefined, head.rotationQuaternion, undefined);
            rotate(head, output, offset);
            offset += 4;
            for (const hand of hands) { rotate(hand, output, offset); offset += 4; }
            visual.position.x += output[offset];
            visual.position.y += output[offset + 1];
            visual.position.z += output[offset + 2];
        }

        return { apply, reset: () => neck.rotationQuaternion.copyFrom(neckRest) };
    }

    root.UltimaCharacterRestPose = { bind };
})(globalThis);
