import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { AuthApiService } from './auth-api.service';
import { SesionService } from './sesion.service';
import { ErrorApi } from '../services/error-api';
@Component({ selector:'cn-login', imports:[ReactiveFormsModule,MatButtonModule,MatFormFieldModule,MatIconModule,MatInputModule], templateUrl:'./login.component.html', styleUrl:'./login.component.scss' })
export class LoginComponent {
  private readonly fb=inject(FormBuilder);
  private readonly api=inject(AuthApiService);
  private readonly sesion=inject(SesionService);
  private readonly router=inject(Router);
  protected readonly mensajeLogin=signal<string|null>(null);
  protected readonly verificando=signal(false);
  protected readonly verClave=signal(false);
  protected readonly formulario=this.fb.nonNullable.group({ usuario:['',[Validators.required,Validators.maxLength(200)]], clave:['',[Validators.required,Validators.maxLength(200)]] });
  protected iniciarSesion():void {
    if(this.verificando()) return;
    this.formulario.markAllAsTouched();
    if(this.formulario.invalid) return;
    this.mensajeLogin.set(null); this.verificando.set(true);
    const {usuario,clave}=this.formulario.getRawValue();
    this.api.iniciarSesion(usuario,clave).subscribe({next:r=>{this.verificando.set(false);this.sesion.establecer(r.token);void this.router.navigate(['/dashboard']);},error:(e:ErrorApi)=>{this.verificando.set(false);this.mensajeLogin.set(e.status===401?'Usuario o contraseña incorrectos.':e.mensaje);}});
  }
}
