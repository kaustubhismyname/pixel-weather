/* The newest C library has a new edition of fmod, and a program linked there asks for it. The first one
   gives the same numbers, and with it the program also runs on systems from 2022 on. */
__asm__(".symver first_fmod,fmod@GLIBC_2.2.5");
double first_fmod(double, double);
double __wrap_fmod(double a, double b) { return first_fmod(a, b); }
