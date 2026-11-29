import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthApiService } from './auth-api.service';
import { SesionService } from './sesion.service';
import { ErrorApi } from '../services/error-api';
@Component({selector:'cn-cambiar-clave', imports:[ReactiveFormsModule,MatButtonModule,MatFormFieldModule,MatInputModule], template:`<h1>Cambiar contraseña</h1><form [formGroup]="form" (ngSubmit)="guardar()" style="display:grid;gap:12px;max-width:440px"><mat-form-field><mat-label>Contraseña actual</mat-label><input matInput type="password" autocomplete="current-password" formControlName="actual"></mat-form-field><mat-form-field><mat-label>Nueva contraseña (mínimo 8 caracteres)</mat-label><input matInput type="password" autocomplete="new-password" formControlName="nueva"></mat-form-field><mat-form-field><mat-label>Confirmar contraseña</mat-label><input matInput type="password" autocomplete="new-password" formControlName="confirmacion"></mat-form-field><p role="alert">{{ mensaje() }}</p><button mat-flat-button type="submit" [disabled]="ocupado()">Guardar y volver a iniciar sesión</button></form>`})
export class CambiarClaveComponent {
 private readonly fb=inject(FormBuilder); private readonly api=inject(AuthApiService); private readonly sesion=inject(SesionService); private readonly router=inject(Router);
 protected readonly mensaje=signal(''); protected readonly ocupado=signal(false);
 protected readonly form=this.fb.nonNullable.group({actual:['',[Validators.required,Validators.maxLength(200)]],nueva:['',[Validators.required,Validators.minLength(8),Validators.maxLength(200)]],confirmacion:['',Validators.required]});
 protected guardar(){if(this.ocupado())return;const {actual,nueva,confirmacion}=this.form.getRawValue();if(this.form.invalid||nueva!==confirmacion){this.mensaje.set('Revise los campos y confirme la nueva contraseña.');return;}this.ocupado.set(true);this.api.cambiarClave(actual,nueva).subscribe({next:()=>{this.sesion.cerrar();void this.router.navigate(['/login']);},error:(e:ErrorApi)=>{this.ocupado.set(false);this.mensaje.set(e.mensaje);}});}
}
