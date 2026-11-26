import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { forkJoin, finalize } from 'rxjs';
import { urlApi } from '../../core/services/api-url';
import { SesionService } from '../../core/auth/sesion.service';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
interface Usuario {usuarioId:number;rolId:number;nombreUsuario:string;nombre:string;correo:string;activo:boolean;rol:string;}
interface Rol {rolId:number;nombre:string;descripcion:string;}
@Component({selector:'cn-usuarios',imports:[FormsModule,FechaPipe],template:`
<div class="cn-pagina"><h1>Usuarios y roles</h1>
<section class="cn-tarjeta"><h2>Sesión actual</h2><p>{{ actual()?.nombre || sesion.nombreVisible() }} · {{ actual()?.rol || 'Consultando' }} · Vence {{ sesion.expiraEn() | fecha }}</p></section>
@if(mensaje()){<p role="status">{{mensaje()}}</p>}
<section class="cn-tarjeta"><h2>Usuarios</h2><div class="acciones"><input aria-label="Buscar usuarios" placeholder="Buscar por nombre, correo o rol" [(ngModel)]="busqueda"><button (click)="nuevo()" [disabled]="ocupado()">Nuevo usuario</button><button (click)="cargar()" [disabled]="ocupado()">Actualizar</button></div>
<div class="tabla"><table><thead><tr><th>Usuario</th><th>Nombre</th><th>Correo</th><th>Rol</th><th>Estado</th><th>Acciones</th></tr></thead><tbody>@for(u of filtrados();track u.usuarioId){<tr><td>{{u.nombreUsuario}}</td><td>{{u.nombre}}</td><td>{{u.correo}}</td><td>{{u.rol}}</td><td>{{u.activo?'Activo':'Inactivo'}}</td><td><button (click)="editar(u)" [disabled]="ocupado()">Editar</button> <button (click)="estado(u)" [disabled]="ocupado() || u.usuarioId===sesion.usuarioId()">{{u.activo?'Desactivar':'Activar'}}</button> <button (click)="restablecer(u)" [disabled]="ocupado()">Clave</button></td></tr>}@empty{<tr><td colspan="6">Sin resultados</td></tr>}</tbody></table></div></section>
@if(modo==='editar'){<section class="cn-tarjeta"><h2>{{id?'Editar usuario':'Crear usuario'}}</h2><form #form="ngForm" (ngSubmit)="guardar()"><label>Usuario<input name="usuario" required pattern="[a-zA-Z0-9._-]+" maxlength="50" [(ngModel)]="datos.nombreUsuario"></label><label>Nombre<input name="nombre" required maxlength="150" [(ngModel)]="datos.nombre"></label><label>Correo<input name="correo" type="email" email required maxlength="200" [(ngModel)]="datos.correo"></label><label>Rol<select name="rol" required [(ngModel)]="datos.rolId" [disabled]="id===sesion.usuarioId()">@for(r of roles();track r.rolId){<option [ngValue]="r.rolId">{{r.nombre}}</option>}</select></label>@if(!id){<label>Contraseña inicial<input name="clave" type="password" autocomplete="new-password" required minlength="8" maxlength="200" [(ngModel)]="datos.clave"></label>}<button [disabled]="form.invalid || ocupado()">Guardar</button> <button type="button" (click)="cancelar()">Cancelar</button></form></section>}
@if(modo==='clave'){<section class="cn-tarjeta"><h2>Restablecer contraseña de {{objetivo}}</h2><form #cf="ngForm" (ngSubmit)="guardarClave()"><label>Nueva contraseña<input name="clave" type="password" autocomplete="new-password" required minlength="8" maxlength="200" [(ngModel)]="clave"></label><button [disabled]="cf.invalid || ocupado()">Restablecer</button> <button type="button" (click)="cancelar()">Cancelar</button></form></section>}
<section class="cn-tarjeta"><h2>Roles disponibles</h2>@for(r of roles();track r.rolId){<p><strong>{{r.nombre}}</strong> — {{r.descripcion}}</p>}<p>La API valida los permisos en cada operación.</p></section></div>`,styles:[`table{width:100%;border-collapse:collapse}td,th{text-align:left;padding:10px;border-bottom:1px solid #ddd}.tabla{overflow:auto}.acciones{display:flex;gap:10px;flex-wrap:wrap;margin-bottom:12px}input,select,button{padding:8px;border:1px solid #aab5c4;border-radius:5px;font:inherit}button{cursor:pointer;background:#17365d;color:white}button:disabled{opacity:.5}label{display:grid;gap:4px;margin:10px 0;max-width:450px}`]})
export class UsuariosComponent implements OnInit {
 private http=inject(HttpClient); protected sesion=inject(SesionService); usuarios=signal<Usuario[]>([]);roles=signal<Rol[]>([]);actual=signal<{nombre:string;rol:string}|null>(null);mensaje=signal('');ocupado=signal(false);busqueda='';modo='';id:number|null=null;objetivo='';clave='';datos={nombreUsuario:'',nombre:'',correo:'',rolId:2,clave:''};
 ngOnInit(){this.cargar();}
 filtrados(){const q=this.busqueda.trim().toLowerCase();return this.usuarios().filter(u=>[u.nombre,u.nombreUsuario,u.correo,u.rol].some(v=>v.toLowerCase().includes(q)));}
 error(e:{mensaje?:string}){this.mensaje.set(e.mensaje||'No se pudo completar la operación.');}
 cargar(){this.ocupado.set(true);forkJoin({usuarios:this.http.get<Usuario[]>(urlApi('/api/usuarios')),roles:this.http.get<Rol[]>(urlApi('/api/roles')),actual:this.http.get<{nombre:string;rol:string}>(urlApi('/api/auth/me'))}).pipe(finalize(()=>this.ocupado.set(false))).subscribe({next:r=>{this.usuarios.set(r.usuarios);this.roles.set(r.roles);this.actual.set(r.actual);},error:e=>this.error(e)});}
 nuevo(){this.id=null;this.datos={nombreUsuario:'',nombre:'',correo:'',rolId:this.roles().find(r=>r.nombre==='VENDEDOR')?.rolId??2,clave:''};this.modo='editar';}
 editar(u:Usuario){this.id=u.usuarioId;this.datos={nombreUsuario:u.nombreUsuario,nombre:u.nombre,correo:u.correo,rolId:u.rolId,clave:''};this.modo='editar';}
 cancelar(){this.modo='';this.clave='';this.datos.clave='';}
 guardar(){const {clave,...resto}=this.datos;const req=this.id?this.http.put(urlApi('/api/usuarios/'+this.id),resto):this.http.post(urlApi('/api/usuarios'),{...resto,clave});this.ejecutar(req);}
 estado(u:Usuario){if(confirm((u.activo?'Desactivar ':'Activar ')+u.nombreUsuario+'?'))this.ejecutar(this.http.patch(urlApi('/api/usuarios/'+u.usuarioId+'/estado'),{activo:!u.activo}));}
 restablecer(u:Usuario){this.id=u.usuarioId;this.objetivo=u.nombreUsuario;this.clave='';this.modo='clave';}
 guardarClave(){this.ejecutar(this.http.put(urlApi('/api/usuarios/'+this.id+'/clave'),{clave:this.clave}));}
 private ejecutar(req:import('rxjs').Observable<unknown>){this.ocupado.set(true);req.pipe(finalize(()=>this.ocupado.set(false))).subscribe({next:()=>{this.cancelar();this.mensaje.set('Cambio guardado.');this.cargar();},error:e=>this.error(e)});}
}
