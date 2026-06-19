using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace TechLeadAgente.Application.Plugins {
    public class TechLeadPlugin {
        [KernelFunction]
        [Description("Executa uma análise estática e conceitual de um trecho de código fonte, identificando violações de SOLID e Clean Architecture.")]
        public string AnalisarBoasPraticas([Description("O código fonte C# que precisa ser revisado")] string codigo) {

            return codigo;
        }
    }
}
