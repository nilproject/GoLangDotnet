package main

import "fmt"
//import "strconv"
import "debug"

func main() {

	debug.Break();

	s := "abcd"
	for index, c := range s {
		fmt.Print(index, ":", c, "\n")
	}
}


