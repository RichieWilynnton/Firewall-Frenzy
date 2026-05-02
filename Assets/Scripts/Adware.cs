class Adware : Enemy
{
    protected override void OnEnemyAwake()
    {
        movementDirection = MovementDirection.STATIC;
    }

    public override void OnDamagePassive()
    {

    }

    public override void OnDeathPassive()
    {

    }
}
