import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { ProductosService } from '../productos/productos.service';
import { BodegasService } from '../../core/services/bodegas.service';
import { InventarioService } from './inventario.service';
import { ProductoDto, BodegaDto, StockDto } from '../../core/models/api.models';
import { urlApi } from '../../core/services/api-url';
import { aErrorApi } from '../../core/services/error-api';
@Component({selector:'cn-movimiento-manual',imports:[FormsModule,RouterLink],templateUrl:'./movimiento-manual.component.html',styles:[`label{display:block;margin:12px 0} input,select,textarea{display:block;width:100%;max-width:520px;padding:9px;box-sizing:border-box} button{padding:9px 16px;margin:6px 6px 6px 0} .datos{display:flex;gap:24px;flex-wrap:wrap;margin:16px 0}`]})
export class MovimientoManualComponent {
 private productosApi=inject(ProductosService); private bodegasApi=inject(BodegasService); private inventario=inject(InventarioService); private http=inject(HttpClient);
 productos=signal<ProductoDto[]>([]); bodegas=signal<BodegaDto[]>([]); stock=signal<StockDto|null>(null); listo=signal(false); ocupado=signal(false); buscando=signal(false); error=signal(''); exito=signal('');
 texto=''; pagina=1; total=0; productoId:number|null=null; bodegaId:number|null=null; tipo='ENTRADA'; cantidad:number|null=1; referencia=''; motivo=''; private revision=0;
 constructor(){this.buscar();this.bodegasApi.listar(true).subscribe({next:b=>this.bodegas.set(b),error:e=>this.error.set(aErrorApi(e).mensaje)});}
 buscar(pagina=1){if(this.buscando())return;this.buscando.set(true);this.pagina=pagina;this.productoId=null;this.consultar();this.productosApi.listar({texto:this.texto,activo:true,pagina,tamanoPagina:50}).subscribe({next:r=>{this.productos.set(r.items);this.total=r.totalRegistros;this.buscando.set(false);},error:e=>{this.error.set(aErrorApi(e).mensaje);this.buscando.set(false);}});}
 consultar(){const rev=++this.revision;this.stock.set(null);this.listo.set(false);if(!this.productoId||!this.bodegaId)return;this.inventario.stock({productoId:this.productoId,bodegaId:this.bodegaId,pagina:1,tamanoPagina:1}).subscribe({next:r=>{if(rev===this.revision){this.stock.set(r.items[0]??null);this.listo.set(true);}},error:e=>{if(rev===this.revision)this.error.set(aErrorApi(e).mensaje);}});}
 get fisico(){return this.stock()?.cantidadFisica??0;} get reservado(){return this.stock()?.cantidadReservada??0;} get nuevo(){return this.fisico+(['ENTRADA','AJUSTE_POS'].includes(this.tipo)?1:-1)*(this.cantidad??0);}
 get valido(){return this.listo()&&!!this.productoId&&!!this.bodegaId&&Number.isInteger(this.cantidad)&&Number(this.cantidad)>0&&this.nuevo>=this.reservado&&this.nuevo<=2147483647&&!!this.motivo.trim()&&this.motivo.length<=1000&&this.referencia.length<=120;}
 guardar(){if(!this.valido||this.ocupado())return;if(!window.confirm('¿Registrar este movimiento? No se podrá eliminar.'))return;this.ocupado.set(true);this.error.set('');this.exito.set('');this.http.post<{movimientoId:number}>(urlApi('/api/inventario/movimientos'),{productoId:this.productoId,bodegaId:this.bodegaId,tipo:this.tipo,cantidad:this.cantidad,referencia:this.referencia,motivo:this.motivo}).subscribe({next:r=>{this.exito.set('Movimiento #'+r.movimientoId+' registrado.');this.cantidad=1;this.motivo='';this.referencia='';this.ocupado.set(false);this.consultar();},error:e=>{this.error.set(aErrorApi(e).mensaje+' Verifique el Kardex antes de repetir si se perdió la conexión.');this.ocupado.set(false);this.consultar();}});}
}
