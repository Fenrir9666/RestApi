namespace RestApi.Negocio
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Microsoft.Data.SqlClient;
    using RestApi.Datos;
    using RestApi.Entidades;

    public class CategoriaServicio
    {
        private readonly ICategoriaRepositorio _repo;

        public CategoriaServicio(ICategoriaRepositorio repo)
        {
            _repo = repo;
        }

        // =========================================================================
        // LISTAR: Obtiene todas las categorías
        // =========================================================================
        public async Task<List<Categoria>> ListarTodosAsync()
        {
            // Corregido: Retornaba List<Plato>, ahora retorna List<Categoria>
            return await _repo.ObtenerTodosAsync();
        }

        // =========================================================================
        // OBTENER POR ID: Busca una categoría por su ID o lanza error si no existe
        // =========================================================================
        public async Task<Categoria> ObtenerPorIdAsync(int id)
        {
            // Corregido: Se cambió el nombre de la variable 'plato' a 'categoria'
            var categoria = await _repo.ObtenerPorIdAsync(id);

            if (categoria == null)
                throw new KeyNotFoundException($"No se encontró la categoría con el ID {id}.");

            return categoria;
        }

        // =========================================================================
        // REGISTRAR: Valida los datos básicos antes de insertar la categoría
        // =========================================================================
        public async Task<int> RegistrarCategoriaAsync(Categoria categoria)
        {
            categoria.Nombre = ValidarNombre(categoria.Nombre);

            if (await _repo.ExisteNombreAsync(categoria.Nombre))
                throw new InvalidOperationException($"Ya existe la categoría '{categoria.Nombre}'.");

            return await _repo.AgregarAsync(categoria);
        }

        // =========================================================================
        // ACTUALIZAR: Modifica una categoría existente aplicando validaciones
        // =========================================================================
        public async Task ActualizarAsync(Categoria c)
        {
            if (c.Id <= 0)
                throw new ArgumentException("Debe indicar una categoría válida.");

            c.Nombre = ValidarNombre(c.Nombre);

            if (await _repo.ExisteNombreAsync(c.Nombre, c.Id))
                throw new InvalidOperationException($"Ya existe la categoría '{c.Nombre}'.");

            var actualizado = await _repo.ActualizarAsync(c);

            if (!actualizado)
            {
                throw new KeyNotFoundException($"No existe la categoría con el ID {c.Id}.");
            }
        }

        private static string ValidarNombre(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("El nombre de la categoría es obligatorio.");

            var limpio = nombre.Trim();
            if (limpio.Length > 100)
                throw new ArgumentException("El nombre no puede superar los 100 caracteres.");

            return limpio;
        }

        // =========================================================================
        // ELIMINAR: Realiza el borrado de la categoría validando integridad
        // =========================================================================
        public async Task<bool> EliminarCategoriaAsync(int id)
        {
            var categoria = await _repo.ObtenerPorIdAsync(id);
            if (categoria == null)
            {
                throw new KeyNotFoundException($"No se pudo eliminar, la categoría con ID {id} no existe.");
            }

            var platosAsociados = await _repo.ContarPlatosAsync(id);
            if (platosAsociados > 0)
            {
                throw new InvalidOperationException($"No se puede eliminar la categoría '{categoria.Nombre}' porque tiene {platosAsociados} plato(s) asociado(s).");
            }

            var eliminado = await _repo.EliminarAsync(id);
            if (!eliminado)
            {
                throw new KeyNotFoundException($"No se pudo eliminar, la categoría con ID {id} no existe.");
            }

            return true;
        }
    }
}
