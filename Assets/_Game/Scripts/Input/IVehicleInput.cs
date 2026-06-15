namespace OutRunGame.Input
{
    /// <summary>
    /// Contrato de entrada do veículo. Desacopla a fonte (teclado de debug, botões
    /// de toque, IA) do consumidor (ArcadeCarController, DriftModule).
    ///
    /// O acelerador é AUTOMÁTICO no design — por isso não há "Throttle" aqui.
    /// </summary>
    public interface IVehicleInput
    {
        /// <summary>Esterçamento: -1 (esquerda total) .. +1 (direita total).</summary>
        float Steer { get; }

        /// <summary>Botão de drift/powerslide pressionado.</summary>
        bool DriftHeld { get; }

        /// <summary>Botão de freio pressionado.</summary>
        bool BrakeHeld { get; }
    }
}
