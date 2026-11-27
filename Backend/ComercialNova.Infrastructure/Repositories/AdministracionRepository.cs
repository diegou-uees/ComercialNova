using ComercialNova.Application.Interfaces;
using ComercialNova.Application.Exceptions;
using ComercialNova.Infrastructure.Data;
using Dapper;
using Npgsql;
namespace ComercialNova.Infrastructure.Repositories;
public sealed class AdministracionRepository(BaseDatos db) : IAdministracionRepository
{
 const string SelectUsuario = "SELECT u.usuario_id,u.rol_id,u.nombre_usuario,u.nombre,u.correo,u.activo,r.nombre AS rol FROM nova.usuario u JOIN nova.rol r USING(rol_id)";
 public Task<IEnumerable<UsuarioAdmin>> Usuarios(CancellationToken ct) => db.ConsultarAsync(c=>c.QueryAsync<UsuarioAdmin>(db.Comando(SelectUsuario+" ORDER BY u.nombre_usuario",null,ct)),ct);
 public Task<IEnumerable<RolAdmin>> Roles(CancellationToken ct) => db.ConsultarAsync(c=>c.QueryAsync<RolAdmin>(db.Comando("SELECT rol_id,nombre,descripcion FROM nova.rol ORDER BY rol_id",null,ct)),ct);
 public Task<IEnumerable<ParametroAdmin>> Parametros(CancellationToken ct) => db.ConsultarAsync(c=>c.QueryAsync<ParametroAdmin>(db.Comando("SELECT clave,valor,descripcion FROM nova.parametro WHERE clave IN ('RESERVA_MINUTOS','STOCK_BAJO_UMBRAL','ALERTA_VENCIMIENTO_MINUTOS','DASHBOARD_MAX_PAGINAS','RESERVAS_MAX_PEDIDOS','ZONA_HORARIA') ORDER BY clave",null,ct)),ct);
 async Task Bloquear(NpgsqlConnection c,NpgsqlTransaction t,long actor,CancellationToken ct)
 {
  await c.ExecuteAsync(db.Comando("LOCK TABLE nova.usuario IN SHARE ROW EXCLUSIVE MODE",null,ct,t));
  if (!await c.ExecuteScalarAsync<bool>(db.Comando("SELECT EXISTS(SELECT 1 FROM nova.usuario u JOIN nova.rol r USING(rol_id) WHERE u.usuario_id=@actor AND u.activo AND r.nombre='ADMINISTRADOR')",new {actor},ct,t))) throw new ConflictoException("ADMIN_REQUERIDO","La sesión ya no tiene permisos administrativos.");
 }
 async Task<UsuarioAdmin> Obtener(NpgsqlConnection c,NpgsqlTransaction t,long id,CancellationToken ct) => await c.QuerySingleOrDefaultAsync<UsuarioAdmin>(db.Comando(SelectUsuario+" WHERE u.usuario_id=@id",new{id},ct,t)) ?? throw new ConflictoException("USUARIO_INEXISTENTE","Usuario inexistente.");
 async Task Auditar(NpgsqlConnection c,NpgsqlTransaction t,long actor,string entidad,long id,string accion,object detalle,CancellationToken ct) => await c.ExecuteAsync(db.Comando("INSERT INTO nova.auditoria(usuario_id,entidad,registro_id,accion,detalle) VALUES(@actor,@entidad,@id,@accion,CAST(@json AS jsonb))",new{actor,entidad,id,accion,json=System.Text.Json.JsonSerializer.Serialize(detalle)},ct,t));
 public Task<long> Guardar(long actor,long? id,string usuario,string nombre,string correo,long rol,string? hash,CancellationToken ct) => db.EnTransaccionAsync(async(c,t)=>{
  await Bloquear(c,t,actor,ct);
  if(id is null){ var nuevo=await c.ExecuteScalarAsync<long>(db.Comando("INSERT INTO nova.usuario(nombre_usuario,nombre,correo,rol_id,clave_hash) VALUES(@usuario,@nombre,@correo,@rol,@hash) RETURNING usuario_id",new{usuario,nombre,correo,rol,hash},ct,t)); await Auditar(c,t,actor,"usuario",nuevo,"CREAR",new{usuario,nombre,correo,rol},ct); return nuevo; }
  var anterior=await Obtener(c,t,id.Value,ct);
  if(id==actor && anterior.RolId!=rol) throw new ConflictoException("AUTO_ROL","No puede cambiar su propio rol.");
  await c.ExecuteAsync(db.Comando("UPDATE nova.usuario SET nombre_usuario=@usuario,nombre=@nombre,correo=@correo,rol_id=@rol WHERE usuario_id=@id",new{id,usuario,nombre,correo,rol},ct,t));
  await Auditar(c,t,actor,"usuario",id.Value,"EDITAR",new{anterior,nuevo=new{usuario,nombre,correo,rol}},ct); return id.Value;
 },ct);
 public Task Estado(long actor,long id,bool activo,CancellationToken ct)=>db.EnTransaccionAsync(async(c,t)=>{await Bloquear(c,t,actor,ct); var anterior=await Obtener(c,t,id,ct); if(actor==id&&!activo) throw new ConflictoException("AUTO_DESACTIVACION","No puede desactivar su propia cuenta."); await c.ExecuteAsync(db.Comando("UPDATE nova.usuario SET activo=@activo WHERE usuario_id=@id",new{id,activo},ct,t)); await Auditar(c,t,actor,"usuario",id,"ESTADO",new{anterior=anterior.Activo,nuevo=activo},ct);},ct);
 public Task Clave(long actor,long id,string hash,CancellationToken ct)=>db.EnTransaccionAsync(async(c,t)=>{await Bloquear(c,t,actor,ct); await Obtener(c,t,id,ct); await c.ExecuteAsync(db.Comando("UPDATE nova.usuario SET clave_hash=@hash WHERE usuario_id=@id",new{id,hash},ct,t)); await Auditar(c,t,actor,"usuario",id,"RESTABLECER_CLAVE",new{restablecida=true},ct);},ct);
 public Task Parametro(long actor,string clave,string valor,CancellationToken ct)=>db.EnTransaccionAsync(async(c,t)=>{await Bloquear(c,t,actor,ct); var anterior=await c.ExecuteScalarAsync<string>(db.Comando("SELECT valor FROM nova.parametro WHERE clave=@clave FOR UPDATE",new{clave},ct,t)); if(anterior is null) throw new ConflictoException("PARAMETRO_INEXISTENTE","Parámetro inexistente."); await c.ExecuteAsync(db.Comando("UPDATE nova.parametro SET valor=@valor WHERE clave=@clave",new{clave,valor},ct,t)); await Auditar(c,t,actor,"parametro",0,"MODIFICAR",new{clave,anterior,nuevo=valor},ct);},ct);
}
