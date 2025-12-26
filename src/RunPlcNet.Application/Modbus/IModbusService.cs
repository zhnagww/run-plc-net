namespace RunPlcNet.Application.Modbus;

public interface IModbusService
{
    Task<short> ReadHoldingRegisterShortAsync(string ipAddr, int portNo, int offset, byte slaveId = 1, CancellationToken cancellationToken = default);

    Task WriteSingleRegisterShortAsync(string ipAddr, int portNo, int offset, short value, byte slaveId = 1, CancellationToken cancellationToken = default);
}
