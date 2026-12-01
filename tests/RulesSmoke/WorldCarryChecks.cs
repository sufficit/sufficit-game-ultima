using Ultima.Terrain;

internal static class WorldCarryChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("carregar separa objetos soltos, plantas e árvores", WorldCarry.Kind("prop.log") == 1 &&
            WorldCarry.Kind("rock.boulder") == 1 && WorldCarry.Kind("flora.fern") == 2 &&
            WorldCarry.Kind("scenery.bush") == 2 && WorldCarry.Kind("tree.pine") == 0 &&
            WorldCarry.Kind("prop.lantern") == 0);
        double[] items = [0, .3, -.6, .2, .4, .5, 2, 0, .3, 2.4, .6, .9, .6, 1,
            0, 1.7, .7, .3, .8, .3, 2, 0, .3, 1.2, .25, .5, .55, 2, 0, .5, .6, .7, 2, 1.5, 1];
        check("carregar escolhe o objeto alcançável à frente e ignora o grande demais",
            WorldCarry.Select(0, 0, 0, 0, items) == 3 && WorldCarry.Select(0, 0, 0, Math.PI, items) == 0 &&
            WorldCarry.Select(0, 0, 10, 0, items) == -1);

        var carry = new WorldCarry();
        Span<double> pose = stackalloc double[8];
        carry.Begin(2);
        carry.Advance(.32, pose);
        check("arrancar espera o personagem alcançar a planta", pose[0] == 0 && pose[1] > .45);
        carry.Advance(.08, pose);
        check("o objeto é levantado progressivamente", pose[0] == 1 && pose[5] is > 0 and < .4);
        carry.Advance(.5, pose);
        check("pose estabiliza com os itens nas mãos", pose[0] == 1 && pose[1] < .001 && pose[3] < -.9 && pose[5] == 1 && pose[7] > 0);
        carry.End();
        check("soltar libera as mãos", !carry.Active && !carry.Attached);

        var site = WorldCarry.DropSite(2, 3, Math.PI / 2, .2, 1.2);
        check("solta um tronco de lado e à frente do jogador",
            Math.Abs(site[0] - 2.72) < 1e-10 && Math.Abs(site[1] - 3) < 1e-10 &&
            Math.Abs(site[3] - .2) < 1e-10 && Math.Abs(site[4] - 1.2) < 1e-10);
        double Drop(double[] ground, double[] obstacles) =>
            WorldCarry.DropHeight(site[0], site[1], site[3], site[4], .4, .03, ground, obstacles);
        check("apoio usa a altura do terreno sem ocupar um sólido",
            Drop([0, .02, .03, .04, .1], [2, 3, 1, 5, 2, 3]) == .1 &&
            double.IsNaN(Drop([0, 0, 0, 0, 0], [2, 3, 1, 5, 0, 1])) &&
            double.IsNaN(Drop([0, 0, -.5, 0, 0], [])));

        var buttons = new PlayerGamepadButtons();
        var pressed = buttons.Update(1 << 5, (_, _) => false);
        var held = buttons.Update(1 << 5, (_, _) => false);
        check("RB carrega ou solta uma vez por acionamento",
            pressed.HasFlag(PlayerGamepadButtons.Events.Carry) && !held.HasFlag(PlayerGamepadButtons.Events.Carry));
    }
}
