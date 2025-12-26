using Modbus.Device;
using RunPlcNet.Application.Modbus;
using System.IO;
using System.Net.Sockets;

namespace RunPlcNet.Infrastructure.Modbus;

public class NModbusService : IModbusService
{
    private const int DefaultConnectTimeoutMs = 3000;

    public async Task<short> ReadHoldingRegisterShortAsync(string ipAddr, int portNo, int offset, byte slaveId = 1, CancellationToken cancellationToken = default)
    {
        Validate(ipAddr, portNo, offset);

        return await Task.Run(() =>
        {
            using (var client = new TcpClient())
            {
                try
                {
                    client.ReceiveTimeout = DefaultConnectTimeoutMs;
                    client.SendTimeout = DefaultConnectTimeoutMs;
                    var ar = client.BeginConnect(ipAddr, portNo, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(DefaultConnectTimeoutMs))
                    {
                        throw new TimeoutException($"连接PLC超时：{ipAddr}:{portNo}（{DefaultConnectTimeoutMs}ms）");
                    }

                    client.EndConnect(ar);
                    var master = ModbusIpMaster.CreateIp(client);

                    ushort start = checked((ushort)offset);
                    var data = master.ReadHoldingRegisters(slaveId, start, 1);
                    var raw = data[0];
                    return unchecked((short)raw);
                }
                catch (TimeoutException)
                {
                    throw;
                }
                catch (SocketException ex)
                {
                    throw new InvalidOperationException($"无法连接PLC：{ipAddr}:{portNo}（{ex.SocketErrorCode}）", ex);
                }
                catch (IOException ex)
                {
                    throw new InvalidOperationException($"PLC通信异常：{ipAddr}:{portNo}", ex);
                }
            }
        }, cancellationToken);
    }

    public async Task WriteSingleRegisterShortAsync(string ipAddr, int portNo, int offset, short value, byte slaveId = 1, CancellationToken cancellationToken = default)
    {
        Validate(ipAddr, portNo, offset);

        await Task.Run(() =>
        {
            using (var client = new TcpClient())
            {
                try
                {
                    client.ReceiveTimeout = DefaultConnectTimeoutMs;
                    client.SendTimeout = DefaultConnectTimeoutMs;
                    var ar = client.BeginConnect(ipAddr, portNo, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(DefaultConnectTimeoutMs))
                    {
                        throw new TimeoutException($"连接PLC超时：{ipAddr}:{portNo}（{DefaultConnectTimeoutMs}ms）");
                    }

                    client.EndConnect(ar);
                    var master = ModbusIpMaster.CreateIp(client);

                    ushort addr = checked((ushort)offset);
                    ushort raw = unchecked((ushort)value);
                    master.WriteSingleRegister(slaveId, addr, raw);
                }
                catch (TimeoutException)
                {
                    throw;
                }
                catch (SocketException ex)
                {
                    throw new InvalidOperationException($"无法连接PLC：{ipAddr}:{portNo}（{ex.SocketErrorCode}）", ex);
                }
                catch (IOException ex)
                {
                    throw new InvalidOperationException($"PLC通信异常：{ipAddr}:{portNo}", ex);
                }
            }
        }, cancellationToken);
    }

    private static void Validate(string ipAddr, int portNo, int offset)
    {
        if (string.IsNullOrWhiteSpace(ipAddr))
        {
            throw new InvalidOperationException("IP地址不能为空");
        }

        if (portNo <= 0 || portNo > 65535)
        {
            throw new InvalidOperationException("端口号不合法");
        }

        if (offset < 0 || offset > 65535)
        {
            throw new InvalidOperationException("offset 不合法");
        }
    }
}
